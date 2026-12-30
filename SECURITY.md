# Security Policy

## Supported Versions

We actively provide security updates for the latest minor and patch releases of `Beskar.Networking`.

## Reporting a Vulnerability

We take the security of `Beskar.Networking` (transports, MQTT, Resilient, Raft, Datagram, Jobs, and source generators) seriously. If you discover a potential security vulnerability, please do not disclose it publicly via GitHub issues. Instead, follow this process:

1. **Private Report:** Use GitHub Security Advisories for this repository or contact the maintainer privately with a detailed description of the vulnerability.
2. **Details to Include:**
   * Affected package(s), transport/protocol, and version(s).
   * A clear description of the issue and its potential impact.
   * Steps to reproduce or a minimal Proof of Concept (PoC).
3. **Response Time:** You can expect an acknowledgment of your report within 48-72 hours.

## Our Approach to Security Changes

As with all contributions to this project:

* The maintainer reserves the **exclusive right** to determine whether a reported issue constitutes a security vulnerability.
* We reserve the right to accept, reject, or modify any proposed security patches or PRs.
* Any security-related PRs submitted without prior private discussion may be closed to prevent premature public disclosure.

## Best Practices for Users

When using **Beskar.Networking** in your .NET applications, we recommend:

* Always use **TCP with TLS 1.2/1.3**, **WebSockets over TLS (WSS)**, or **QUIC** when transmitting confidential, authenticated, or regulated data.
* Never transmit passwords, authentication credentials, payment data, or sensitive personal data (PII) over raw UDP (`Beskar.Networking.Transports.Udp`) or `Beskar.Networking.Datagram`.
* Configure appropriate connection limits, timeouts, authentication hooks, and payload size bounds on publicly exposed servers and brokers.
* Regularly update to the latest release to receive the most recent security and protocol-hardening fixes.
* Review source-generated code and build outputs before deployment to ensure they meet your organization's security standards.

## Code Integrity

To maintain the security and quality of the codebase, please ensure all contributions follow [CodeStyle.md](CodeStyle.md):

* **Indentation:** 3 spaces.
* **Language:** C# (English comments and XML documentation).
* **Security First:** Use constant-time comparisons (`CryptographicOperations.FixedTimeEquals`) for secrets/MACs, zero sensitive buffers deterministically where feasible, validate wire inputs strictly, and fail closed.

---

*Thank you for helping keep Beskar.Networking secure.*
