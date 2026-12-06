#!/usr/bin/env python3
"""Exercise issuer-to-BFF Back-Channel Logout over the Aspire Docker network."""

from __future__ import annotations

import json
import sys
import time
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urlparse
from urllib.request import (
    HTTPRedirectHandler,
    HTTPCookieProcessor,
    Request,
    build_opener,
)


ISSUER = "http://localhost:7001"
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


def request(opener, url: str, data: dict[str, str] | None = None):
    body = urlencode(data).encode("utf-8") if data is not None else None
    message = Request(
        url,
        data=body,
        headers={
            "Accept": "text/html,application/json",
            "Content-Type": "application/x-www-form-urlencoded",
        },
    )
    try:
        with opener.open(message, timeout=TIMEOUT_SECONDS) as response:
            return response.status, response.geturl(), response.headers, response.read()
    except HTTPError as error:
        return error.code, error.geturl(), error.headers, error.read()


def fail(message: str) -> None:
    print(f"FAIL: {message}", file=sys.stderr)
    raise SystemExit(1)


def main() -> None:
    cookies = CookieJar()
    browser = build_opener(HTTPCookieProcessor(cookies))
    no_redirect = build_opener(HTTPCookieProcessor(cookies), NoRedirectHandler())

    # Follow the real BFF -> issuer -> test login challenge chain.
    status, final_url, _, body = request(browser, f"{BFF}/bff/login")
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
        f"{ISSUER}/test/login",
        {
            "username": "poc-user",
            "password": "poc-password",
            "__RequestVerificationToken": request_token,
            "returnUrl": return_url,
        },
    )
    if status != 200 or urlparse(final_url).path != BFF_SESSION_PATH:
        fail(f"OIDC Authorization Code + PKCE did not establish the BFF session (HTTP {status}, {final_url}).")

    try:
        session = json.loads(body)
    except json.JSONDecodeError:
        fail("The BFF session endpoint did not return its diagnostic JSON.")

    if session.get("authenticated") is not True or session.get("hasServerSideAccessToken") is not True:
        fail("The BFF session is not authenticated with a server-side access token.")

    print("PASS: networked OIDC login created a server-side BFF session.")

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
            print("PASS: networked Back-Channel Logout revoked the persisted session across both BFF containers.")
            return
        if primary_status not in (200, 302) or replica_status not in (200, 302):
            fail(
                "Unexpected BFF session responses while waiting for Back-Channel Logout: "
                f"primary HTTP {primary_status}, replica HTTP {replica_status}."
            )
        time.sleep(1)

    fail(
        "The BFF session remained authenticated after the issuer's Back-Channel Logout delivery window. "
        "The issuer outbox dispatcher may not have delivered the token or the BFF did not revoke the session."
    )


if __name__ == "__main__":
    try:
        main()
    except (URLError, TimeoutError) as error:
        fail(f"Networked BFF logout smoke test could not reach a required service: {error}")
