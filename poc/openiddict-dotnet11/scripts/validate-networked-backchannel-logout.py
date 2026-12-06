#!/usr/bin/env python3
"""Exercise issuer-to-BFF Back-Channel Logout over the Aspire Docker network."""

from __future__ import annotations

import base64
import hashlib
import json
import secrets
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from urllib.error import HTTPError, URLError
from urllib.parse import parse_qs, urlencode, urlparse
from urllib.request import (
    HTTPRedirectHandler,
    HTTPCookieProcessor,
    Request,
    build_opener,
)


ISSUER = "http://localhost:7001"
ISSUER_REPLICA = "http://localhost:7005"
BFF = "http://localhost:7002"
BFF_REPLICA = "http://localhost:7004"
CLIENT_ID = "rockpedia-bff-poc"
BFF_SESSION_PATH = "/bff/session"
TIMEOUT_SECONDS = 10
LOGOUT_TIMEOUT_SECONDS = 40


class LoginFormParser(HTMLParser):
    def __init__(self) -> None:
        super().__init__()
        self.values: dict[str, str] = {}

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        if tag.lower() != "input":
            return
        values = dict(attrs)
        name = values.get("name")
        value = values.get("value")
        if name and value is not None:
            self.values[name] = value


class NoRedirectHandler(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def request(
    opener,
    url: str,
    data: dict[str, str] | None = None,
    extra_headers: dict[str, str] | None = None,
    timeout: int = TIMEOUT_SECONDS,
):
    body = urlencode(data).encode("utf-8") if data is not None else None
    headers = {
        "Accept": "text/html,application/json",
        "Content-Type": "application/x-www-form-urlencoded",
    }
    if extra_headers:
        headers.update(extra_headers)
    message = Request(url, data=body, headers=headers)
    try:
        with opener.open(message, timeout=timeout) as response:
            return response.status, response.geturl(), response.headers, response.read()
    except HTTPError as error:
        return error.code, error.geturl(), error.headers, error.read()


def fail(message: str) -> None:
    print(f"FAIL: {message}", file=sys.stderr)
    raise SystemExit(1)



def login(
    browser,
    base_url: str = BFF,
    no_redirect=None,
    expected_authorization_authority: str | None = None,
) -> dict[str, object]:
    challenge_opener = no_redirect or browser
    status, _, challenge_headers, _ = request(challenge_opener, f"{base_url}/bff/login")
    if status not in (302, 303):
        fail(f"BFF login did not issue an OIDC challenge (HTTP {status}).")
    authorization_location = challenge_headers.get("Location")
    if not authorization_location:
        fail("BFF OIDC challenge did not contain an authorization redirect.")
    if expected_authorization_authority:
        authorization_uri = urlparse(authorization_location)
        expected_uri = urlparse(expected_authorization_authority)
        if (
            authorization_uri.scheme != expected_uri.scheme
            or authorization_uri.netloc != expected_uri.netloc
            or authorization_uri.path != expected_uri.path
        ):
            fail(
                "BFF replica did not direct the browser to the expected issuer replica authorization endpoint: "
                f"{authorization_location}"
            )

    status, final_url, _, body = request(browser, authorization_location)
    if status != 200 or urlparse(final_url).path != "/test/login":
        fail(f"BFF login did not reach the issuer's POC sign-in form (HTTP {status}, {final_url}).")

    form = LoginFormParser()
    form.feed(body.decode("utf-8", errors="replace"))
    request_token = form.values.get("__RequestVerificationToken")
    return_url = form.values.get("returnUrl")
    if not request_token or not return_url:
        fail("The issuer sign-in form did not contain its antiforgery token and authorization return URL.")

    status, final_url, _, body = request(
        browser,
        f"{urlparse(final_url).scheme}://{urlparse(final_url).netloc}/test/login",
        {
            "username": "poc-user",
            "password": "poc-password",
            "__RequestVerificationToken": request_token,
            "returnUrl": return_url,
        },
    )
    if (
        status != 200
        or urlparse(final_url).path != BFF_SESSION_PATH
        or urlparse(final_url).netloc != urlparse(base_url).netloc
    ):
        fail(f"OIDC Authorization Code + PKCE did not establish the BFF session (HTTP {status}, {final_url}).")

    try:
        session = json.loads(body)
    except json.JSONDecodeError:
        fail("The BFF session endpoint did not return its diagnostic JSON.")
    if session.get("authenticated") is not True or session.get("hasServerSideAccessToken") is not True:
        fail("The BFF session is not authenticated with a server-side access token.")
    return session


def get_csrf_token(opener, base_url: str = BFF) -> str:
    status, _, _, body = request(opener, f"{base_url}/bff/csrf")
    if status != 200:
        fail(f"Could not obtain the BFF antiforgery token (HTTP {status}).")
    try:
        token = json.loads(body).get("requestToken")
    except json.JSONDecodeError:
        fail("The BFF antiforgery endpoint did not return JSON.")
    if not token:
        fail("The BFF antiforgery endpoint did not return a request token.")
    return token


def verify_issuer_session_cookie_replica(browser) -> None:
    primary_status, _, _, primary_body = request(browser, f"{ISSUER}/test/session")
    replica_status, _, _, replica_body = request(browser, f"{ISSUER_REPLICA}/test/session")
    if primary_status != 200 or replica_status != 200:
        fail(
            "The issuer session cookie was not accepted by both issuer instances; "
            f"primary HTTP {primary_status}, replica HTTP {replica_status}."
        )
    primary = json.loads(primary_body)
    replica = json.loads(replica_body)
    if primary.get("sessionId") != replica.get("sessionId"):
        fail("Issuer instances did not decrypt the same authenticated session cookie.")
    print("PASS: both issuer instances decrypted the same persisted issuer session cookie.")


def verify_oidc_token_flow_across_replicas(no_redirect) -> None:
    print("Running authorization-code and refresh-token flow across issuer replicas...")
    redirect_uri = "http://localhost:7002/signin-oidc"
    code_verifier = secrets.token_urlsafe(32)
    code_challenge = base64.urlsafe_b64encode(
        hashlib.sha256(code_verifier.encode("utf-8")).digest()
    ).rstrip(b"=").decode("ascii")
    expected_state = secrets.token_urlsafe(24)
    parameters = {
        "client_id": CLIENT_ID,
        "redirect_uri": redirect_uri,
        "response_type": "code",
        "response_mode": "query",
        "scope": "openid profile offline_access",
        "state": expected_state,
        "nonce": secrets.token_urlsafe(24),
        "code_challenge": code_challenge,
        "code_challenge_method": "S256",
    }
    authorization_status, _, authorization_headers, _ = request(
        no_redirect,
        f"{ISSUER_REPLICA}/connect/authorize?{urlencode(parameters)}",
    )
    if authorization_status not in (302, 303):
        fail(f"Issuer replica authorization endpoint returned HTTP {authorization_status}.")
    location = authorization_headers.get("Location")
    if not location:
        fail("Issuer replica authorization response did not contain a redirect.")
    callback = urlparse(location)
    callback_parameters = parse_qs(callback.query)
    code_values = callback_parameters.get("code")
    state_values = callback_parameters.get("state")
    if callback.path != "/signin-oidc" or not code_values:
        fail(f"Issuer replica did not return an authorization code to the registered callback: {location}")
    if not state_values or state_values[0] != expected_state:
        fail("Issuer replica authorization response did not preserve the client state.")
    authorization_code = code_values[0]

    client_credentials = {
        "client_id": CLIENT_ID,
        "client_secret": "poc-bff-secret",
    }
    code_status, _, _, code_body = request(
        no_redirect,
        f"{ISSUER}/connect/token",
        {
            **client_credentials,
            "grant_type": "authorization_code",
            "code": authorization_code,
            "redirect_uri": redirect_uri,
            "code_verifier": code_verifier,
        },
    )
    if code_status != 200:
        fail(
            "The primary issuer could not redeem the authorization code issued by the replica: "
            f"HTTP {code_status}, {code_body.decode('utf-8', errors='replace')[:1000]}"
        )
    try:
        token_response = json.loads(code_body)
    except json.JSONDecodeError:
        fail("Primary issuer token endpoint did not return JSON for the authorization-code exchange.")
    refresh_token = token_response.get("refresh_token")
    if not refresh_token:
        fail("Cross-replica authorization-code exchange did not return a refresh token.")

    replica_refresh_status, _, _, replica_refresh_body = request(
        no_redirect,
        f"{ISSUER_REPLICA}/connect/token",
        {
            **client_credentials,
            "grant_type": "refresh_token",
            "refresh_token": refresh_token,
        },
    )
    if replica_refresh_status != 200:
        fail(
            "The issuer replica could not redeem the refresh token created by the primary: "
            f"HTTP {replica_refresh_status}, {replica_refresh_body.decode('utf-8', errors='replace')[:1000]}"
        )
    try:
        replica_refresh_response = json.loads(replica_refresh_body)
    except json.JSONDecodeError:
        fail("Issuer replica refresh endpoint did not return JSON.")
    rotated_refresh_token = replica_refresh_response.get("refresh_token")
    if not rotated_refresh_token or rotated_refresh_token == refresh_token:
        fail("Issuer replica did not rotate the shared refresh-token family.")

    # The primary has a Development-only 50-second response hold for the BFF
    # crash scenario. Give this successful control request enough time to finish.
    primary_refresh_status, _, _, primary_refresh_body = request(
        no_redirect,
        f"{ISSUER}/connect/token",
        {
            **client_credentials,
            "grant_type": "refresh_token",
            "refresh_token": rotated_refresh_token,
        },
        timeout=65,
    )
    if primary_refresh_status != 200:
        fail(
            "The primary issuer could not redeem the refresh token created by the replica: "
            f"HTTP {primary_refresh_status}, {primary_refresh_body.decode('utf-8', errors='replace')[:1000]}"
        )
    try:
        primary_refresh_response = json.loads(primary_refresh_body)
    except json.JSONDecodeError:
        fail("Primary issuer refresh endpoint did not return JSON.")
    final_refresh_token = primary_refresh_response.get("refresh_token")
    if not final_refresh_token or final_refresh_token == rotated_refresh_token:
        fail("Primary issuer did not rotate the replica-issued refresh token.")

    print(
        "PASS: authorization codes and refresh-token families were redeemed across issuer replicas; "
        "both issuer instances successfully rotated refresh tokens issued by the other."
    )


def verify_issuer_outbox_crash(
    no_redirect,
    pending_state_field: str,
    phase: str,
    pending_timeout_seconds: int = 20,
) -> None:
    print(f"Running issuer replica failover {phase}...")
    state_path = "/test/backchannel-logout-outbox-state"
    issuer_nodes = {
        "primary": ISSUER,
        "replica": ISSUER_REPLICA,
    }

    owner = None
    original_token_id = None
    deadline = time.monotonic() + pending_timeout_seconds
    while time.monotonic() < deadline and owner is None:
        for node_name, base_url in issuer_nodes.items():
            try:
                status, _, _, body = request(no_redirect, f"{base_url}{state_path}")
                if status != 200:
                    continue
                state = json.loads(body)
                record = state.get("latest")
                if (
                    state.get(pending_state_field, 0) > 0
                    and record
                    and record.get("status") == "processing"
                    and record.get("attempts") == 1
                    and record.get("deliveredAt") is None
                    and record.get("tokenId")
                ):
                    owner = node_name
                    original_token_id = record["tokenId"]
                    break
            except (URLError, TimeoutError, OSError):
                pass
        if owner is None:
            time.sleep(0.5)

    if owner is None or original_token_id is None:
        fail(f"Neither issuer instance entered the expected {phase} window.")

    running_containers = subprocess.run(
        ["docker", "ps", "--format", "{{.ID}} {{.Names}}"],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.splitlines()
    if owner == "replica":
        expected_prefix = "authgateway-poc-api-replica-"
    else:
        expected_prefix = "authgateway-poc-api-"
    owner_containers = [
        parts[0]
        for line in running_containers
        if len(parts := line.split(maxsplit=1)) == 2
        and parts[1].startswith(expected_prefix)
        and (owner == "replica" or not parts[1].startswith("authgateway-poc-api-replica-"))
    ]
    if len(owner_containers) != 1:
        fail(f"Expected exactly one {owner} issuer API container; found {len(owner_containers)}.")

    container_id = owner_containers[0]
    subprocess.run(["docker", "kill", container_id], check=True, capture_output=True, text=True)
    survivor = "replica" if owner == "primary" else "primary"
    survivor_url = issuer_nodes[survivor]
    delivered = None

    # The surviving issuer dispatcher must wait for the dead process's one-minute
    # lease to expire, then redeliver the exact same Logout Token to the BFF.
    deadline = time.monotonic() + 90
    while time.monotonic() < deadline:
        try:
            state_status, _, _, state_body = request(
                no_redirect,
                f"{survivor_url}{state_path}",
            )
            if state_status == 200:
                state = json.loads(state_body)
                candidate = state.get("latest")
                if (
                    candidate
                    and candidate.get("status") == "delivered"
                    and candidate.get("attempts") == 2
                    and candidate.get("deliveredAt") is not None
                ):
                    delivered = candidate
                    break
        except (URLError, TimeoutError, OSError):
            pass
        time.sleep(2)

    if delivered is None:
        fail(f"The surviving {survivor} issuer did not redeliver after the failed {owner} instance lease expired.")
    if delivered.get("tokenId") != original_token_id:
        fail("The surviving issuer generated a different Logout Token instead of retrying the original token.")

    subprocess.run(["docker", "start", container_id], check=True, capture_output=True, text=True)
    owner_url = issuer_nodes[owner]
    healthy = False
    health_deadline = time.monotonic() + 45
    while time.monotonic() < health_deadline:
        try:
            health_status, _, _, _ = request(no_redirect, f"{owner_url}/health/live")
            if health_status == 200:
                healthy = True
                break
        except (URLError, TimeoutError, OSError):
            pass
        time.sleep(1)
    if not healthy:
        fail(f"The killed {owner} issuer instance did not recover after restart.")

    for node_name, base_url in issuer_nodes.items():
        state_status, _, _, state_body = request(no_redirect, f"{base_url}{state_path}")
        if state_status != 200:
            fail(f"The restarted {owner} issuer did not expose diagnostics on {node_name} (HTTP {state_status}).")
        state = json.loads(state_body)
        record = state.get("latest")
        if not record or record.get("status") != "delivered" or record.get("attempts") != 2:
            fail(f"Issuer instance {node_name} does not observe the shared Delivered outbox state: {state}.")
        if record.get("tokenId") != original_token_id:
            fail(f"Issuer instance {node_name} observes a different Logout Token ID.")

    print(
        f"PASS: {owner} issuer was killed {phase}; {survivor} claimed the expired lease, "
        "retried the same Logout Token and persisted Delivered; both instances observe the shared state."
    )

def verify_bff_process_crash(browser, no_redirect) -> None:
    print("Running BFF replica failover during an in-flight refresh...")
    login(browser, no_redirect=no_redirect)
    csrf_token = get_csrf_token(browser)
    baseline_status, _, _, baseline_body = request(
        build_opener(),
        f"{ISSUER}/test/refresh-response-state",
    )
    if baseline_status != 200:
        fail("Could not read the issuer refresh-response baseline before BFF crash injection.")
    baseline_refresh_responses = json.loads(baseline_body).get("refreshResponses", 0)
    executor = ThreadPoolExecutor(max_workers=1)
    refresh_future = executor.submit(
        request,
        no_redirect,
        f"{BFF}/bff/refresh",
        {},
        {"X-CSRF-TOKEN": csrf_token},
    )
    try:
        state_opener = build_opener()
        deadline = time.monotonic() + 25
        state = {}
        while time.monotonic() < deadline:
            status, _, _, body = request(state_opener, f"{ISSUER}/test/refresh-response-state")
            if status == 200:
                state = json.loads(body)
                if state.get("pendingResponses", 0) > 0:
                    break
            time.sleep(1)
        else:
            fail("The issuer never reached the post-rotation/pre-response delay window.")
        if state.get("refreshResponses") != baseline_refresh_responses + 1:
            fail(
                "Expected exactly one additional processed refresh response before stopping the BFF; "
                f"baseline={baseline_refresh_responses}, current={state}."
            )

        running_containers = subprocess.run(
            ["docker", "ps", "--format", "{{.ID}} {{.Names}}"],
            check=True, capture_output=True, text=True,
        ).stdout.splitlines()
        primary_bff_containers = [
            parts[0] for line in running_containers
            if len(parts := line.split(maxsplit=1)) == 2
            and parts[1].startswith("authgateway-poc-bff-")
            and not parts[1].startswith("authgateway-poc-bff-replica-")
        ]
        if len(primary_bff_containers) != 1:
            fail(f"Expected exactly one primary Aspire BFF container; found {len(primary_bff_containers)}.")
        container_id = primary_bff_containers[0]
        subprocess.run(
            ["docker", "stop", "--time", "1", container_id],
            check=True, capture_output=True, text=True,
        )
        try:
            refresh_future.result(timeout=5)
        except Exception:
            pass

        # Keep the primary stopped while the surviving replica takes over the
        # shared session after the 45-second lease expires.
        time.sleep(46)
        retry_csrf = get_csrf_token(browser, BFF_REPLICA)
        retry_status, _, _, _ = request(
            no_redirect, f"{BFF_REPLICA}/bff/refresh", {}, {"X-CSRF-TOKEN": retry_csrf},
        )
        if retry_status != 401:
            fail(f"Expected the surviving BFF replica to require reauthentication; got HTTP {retry_status}.")

        status, _, _, state_body = request(build_opener(), f"{ISSUER}/test/refresh-response-state")
        final_state = json.loads(state_body) if status == 200 else {}
        if final_state.get("refreshResponses") != baseline_refresh_responses + 1:
            fail(
                "The BFF replica appears to have replayed the consumed refresh token: "
                f"baseline={baseline_refresh_responses}, final={final_state}."
            )

        replica_session_status, _, replica_session_headers, _ = request(
            no_redirect, f"{BFF_REPLICA}{BFF_SESSION_PATH}",
        )
        if replica_session_status != 302 or "/connect/authorize" not in replica_session_headers.get("Location", ""):
            fail("The BFF replica did not invalidate the ambiguous refresh session.")

        subprocess.run(["docker", "start", container_id], check=True, capture_output=True, text=True)
        healthy = False
        health_deadline = time.monotonic() + 45
        while time.monotonic() < health_deadline:
            try:
                status, _, _, _ = request(no_redirect, f"{BFF}/health/live")
                if status == 200:
                    healthy = True
                    break
            except (URLError, TimeoutError, OSError):
                pass
            time.sleep(1)
        if not healthy:
            fail("The primary BFF container did not recover after restart.")

        primary_session_status, _, primary_session_headers, _ = request(
            no_redirect, f"{BFF}{BFF_SESSION_PATH}",
        )
        if primary_session_status != 302 or "/connect/authorize" not in primary_session_headers.get("Location", ""):
            fail("The restarted primary BFF did not observe the replica's shared session invalidation.")

        print(
            "PASS: after primary BFF termination, the replica took over the expired session lease, "
            "did not replay the consumed refresh token, invalidated the shared session, and the primary "
            "observed that state after restart."
        )
    finally:
        executor.shutdown(wait=False, cancel_futures=True)

def main() -> None:
    cookies = CookieJar()
    browser = build_opener(HTTPCookieProcessor(cookies))
    no_redirect = build_opener(HTTPCookieProcessor(cookies), NoRedirectHandler())

    # Start the browser OIDC flow on the BFF replica. The browser is redirected
    # to the issuer replica, which serves the sign-in form and receives credentials;
    # the BFF replica redeems the code through the issuer-replica Docker backchannel.
    session = login(
        browser,
        base_url=BFF_REPLICA,
        no_redirect=no_redirect,
        expected_authorization_authority=f"{ISSUER_REPLICA}/connect/authorize",
    )
    primary_status, _, _, primary_body = request(browser, f"{BFF}{BFF_SESSION_PATH}")
    if primary_status != 200:
        fail(f"The primary BFF could not read the session created by the replica (HTTP {primary_status}).")
    primary_session = json.loads(primary_body)
    if primary_session.get("authenticated") is not True or primary_session.get("hasServerSideAccessToken") is not True:
        fail("The primary BFF could not recover the replica-created authenticated server-side session.")
    print("PASS: browser authorization reached the issuer replica; BFF replica completed login and primary BFF loaded the shared session.")
    verify_issuer_session_cookie_replica(browser)
    verify_oidc_token_flow_across_replicas(no_redirect)
    print("PASS: networked OIDC login through the BFF replica created a shared server-side BFF session.")

    # The browser cookie is host-only, not port-scoped. A separate BFF process
    # must be able to load the same opaque handle and unprotect the persisted ticket
    # using the consumer-owned shared PostgreSQL Data Protection key ring.
    status, final_url, _, replica_body = request(
        browser,
        f"{BFF_REPLICA}{BFF_SESSION_PATH}",
    )
    if status != 200 or urlparse(final_url).path != BFF_SESSION_PATH:
        fail(f"The BFF replica could not load the browser session (HTTP {status}, {final_url}).")
    try:
        replica_session = json.loads(replica_body)
    except json.JSONDecodeError:
        fail("The BFF replica session endpoint did not return diagnostic JSON.")
    if replica_session.get("authenticated") is not True or replica_session.get("hasServerSideAccessToken") is not True:
        fail("The BFF replica did not recover the authenticated server-side session.")
    print("PASS: a second BFF container loaded the same opaque cookie and protected server-side ticket.")

    # Sign out directly at the OP, not through the RP's local logout endpoint.
    # The issuer must persist an outbox item and deliver the Logout Token to the
    # separate BFF container; the browser's BFF cookie is intentionally retained.
    logout_query = urlencode(
        {
            "client_id": CLIENT_ID,
            "post_logout_redirect_uri": f"{BFF}/signout-callback-oidc",
            "state": "networked-bcl-smoke",
        }
    )
    status, _, headers, _ = request(
        no_redirect,
        f"{ISSUER}/connect/logout?{logout_query}",
    )
    if status != 302:
        fail(f"Direct OP logout did not return the expected redirect (HTTP {status}).")

    print("PASS: OP logout was initiated independently of the BFF session.")

    deadline = time.monotonic() + LOGOUT_TIMEOUT_SECONDS
    revoked = False
    while time.monotonic() < deadline:
        primary_status, _, primary_headers, _ = request(no_redirect, f"{BFF}{BFF_SESSION_PATH}")
        replica_status, _, replica_headers, _ = request(no_redirect, f"{BFF_REPLICA}{BFF_SESSION_PATH}")
        primary_revoked = (
            primary_status == 302 and
            "/connect/authorize" in primary_headers.get("Location", "")
        )
        replica_revoked = (
            replica_status == 302 and
            "/connect/authorize" in replica_headers.get("Location", "")
        )
        if primary_revoked and replica_revoked:
            revoked = True
            print("PASS: networked Back-Channel Logout revoked the persisted session across both BFF containers.")
            break
        if primary_status not in (200, 302) or replica_status not in (200, 302):
            fail(
                "Unexpected BFF session responses while waiting for Back-Channel Logout: "
                f"primary HTTP {primary_status}, replica HTTP {replica_status}."
            )
        time.sleep(1)

    if not revoked:
        fail(
            "The BFF session remained authenticated after the issuer's Back-Channel Logout delivery window. "
            "The issuer outbox dispatcher may not have delivered the token or the BFF did not revoke the session."
        )

    verify_issuer_outbox_crash(
        no_redirect,
        pending_state_field="pendingAcknowledgements",
        phase="after BFF acceptance but before acknowledgement persistence",
        pending_timeout_seconds=75,
    )

    # Create a second OP/BFF session and outbox item to exercise process death
    # after the durable lease is claimed but before the first HTTP delivery.
    login(
        browser,
        base_url=BFF_REPLICA,
        no_redirect=no_redirect,
        expected_authorization_authority=f"{ISSUER_REPLICA}/connect/authorize",
    )
    dispatch_logout_query = urlencode(
        {
            "client_id": CLIENT_ID,
            "post_logout_redirect_uri": f"{BFF}/signout-callback-oidc",
            "state": "pre-delivery-crash-smoke",
        }
    )
    dispatch_logout_status, _, _, _ = request(
        no_redirect,
        f"{ISSUER_REPLICA}/connect/logout?{dispatch_logout_query}",
    )
    if dispatch_logout_status != 302:
        fail(
            "The second direct OP logout did not create a pre-delivery outbox record "
            f"(HTTP {dispatch_logout_status})."
        )
    verify_issuer_outbox_crash(
        no_redirect,
        pending_state_field="pendingDispatches",
        phase="after durable claim but before HTTP delivery",
    )
    for bff_url in (BFF, BFF_REPLICA):
        status, _, headers, _ = request(no_redirect, f"{bff_url}{BFF_SESSION_PATH}")
        if status != 302 or "/connect/authorize" not in headers.get("Location", ""):
            fail(f"Pre-delivery recovery did not revoke the shared BFF session at {bff_url}.")

    verify_bff_process_crash(browser, no_redirect)


if __name__ == "__main__":
    try:
        main()
    except (URLError, TimeoutError) as error:
        fail(f"Networked Aspire smoke could not reach a required service: {error}")
