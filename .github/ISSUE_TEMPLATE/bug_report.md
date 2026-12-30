---
name: Bug report
about: Create a report to help us improve Beskar.Networking
title: ''
labels: ''
assignees: ''

---

**Describe the bug**
A clear and concise description of what the bug is.

**Package(s) & Version(s)**
List the `Beskar.*` packages and versions you are using (e.g., `Beskar.Mqtt.Server 11.2.2`, `Beskar.Networking.Transports.Tcp 11.2.2`).

**Affected Area / Subsystem**
- [ ] Low-level Transports (TCP / WS / QUIC / UDP / UDS / Named Pipes / Memory)
- [ ] MQTT (Server / Client / Protocol / Topic Generator)
- [ ] Resilient (Server / Client / Framing Protocol Generator)
- [ ] Raft Consensus
- [ ] Datagram (Reliable UDP / NAT)
- [ ] Distributed Jobs (Scheduler / Worker / Client / Job Generator)
- [ ] Other

**Environment**
- OS & Architecture / RID: (e.g., `win-x64`, `linux-x64`, `osx-arm64`)
- .NET SDK & Runtime Version: (output of `dotnet --info`)
- Transport & TLS Setup: (e.g., TCP with TLS 1.3, WSS, QUIC, UDS, Named Pipes, Memory)
- Publishing Mode (if applicable): (e.g., JIT, PublishTrimmed, NativeAOT)

**To Reproduce**
Provide a minimal reproducible code snippet or step-by-step instructions:

```csharp
// Minimal reproduction code
```

**Expected behavior**
A clear and concise description of what you expected to happen.

**Actual behavior / Logs**
Include the full exception message, stack trace, or relevant log/metric output.

**Additional context**
Add any other context about the problem here (network topology, concurrency level, broker/client config, etc.).
