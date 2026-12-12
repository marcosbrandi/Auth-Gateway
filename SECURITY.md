# Security Policy

Auth-Gateway is an identity platform under development. The `master` branch
currently carries architecture/documentation only; the isolated POC on
`poc/openiddict-dotnet11` is not production software and must never be
deployed or exposed beyond a trusted local machine.

## Reporting a vulnerability

Please do **not** open a public issue for a suspected vulnerability.

Use GitHub private vulnerability reporting for this repository:
<https://github.com/marcosbrandi/Auth-Gateway/security/advisories/new>

Include, when possible:

- a description of the issue and its impact;
- the affected branch, commit, endpoint or document;
- steps to reproduce, without real credentials, tokens or personal data;
- any suggested mitigation.

Reports are reviewed by the repository owner. Please allow reasonable time
for a fix before any public disclosure.

## Scope notes

- Disposable POC credentials in the public history are known test values.
  They are not production credentials and must never be reused; reports that
  only restate their presence are not vulnerabilities by themselves.
- Production security gates (key protection/rotation, registration and
  back-channel logout destination governance, rate limiting, retention and
  operations) are tracked in `PROJECT_MEMORY.md` and
  `docs/project-status.md` and remain open until explicitly closed.
