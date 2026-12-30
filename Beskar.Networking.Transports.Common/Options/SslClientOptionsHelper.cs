using System.Net.Security;

namespace Beskar.Networking.Transports.Common.Options;

/// <summary>
/// Helper utilities for cloning <see cref="SslClientAuthenticationOptions"/> with a fallback SNI target host
/// without mutating caller-owned instances.
/// </summary>
public static class SslClientOptionsHelper
{
   /// <summary>Returns <paramref name="options"/> with <see cref="SslClientAuthenticationOptions.TargetHost"/> populated when missing.</summary>
   public static SslClientAuthenticationOptions? WithTargetHostFallback(
      SslClientAuthenticationOptions? options,
      string? targetHost,
      bool createDefaultIfNull = false)
   {
      if (options is null)
      {
         if (!createDefaultIfNull)
         {
            return null;
         }

         return new SslClientAuthenticationOptions
         {
            TargetHost = targetHost
         };
      }

      if (!string.IsNullOrEmpty(options.TargetHost) || string.IsNullOrEmpty(targetHost))
      {
         return options;
      }

      return new SslClientAuthenticationOptions
      {
         AllowRenegotiation = options.AllowRenegotiation,
         AllowTlsResume = options.AllowTlsResume,
         ApplicationProtocols = options.ApplicationProtocols,
         CertificateChainPolicy = options.CertificateChainPolicy,
         CertificateRevocationCheckMode = options.CertificateRevocationCheckMode,
         CipherSuitesPolicy = options.CipherSuitesPolicy,
         ClientCertificateContext = options.ClientCertificateContext,
         ClientCertificates = options.ClientCertificates,
         EnabledSslProtocols = options.EnabledSslProtocols,
         EncryptionPolicy = options.EncryptionPolicy,
         LocalCertificateSelectionCallback = options.LocalCertificateSelectionCallback,
         RemoteCertificateValidationCallback = options.RemoteCertificateValidationCallback,
         TargetHost = targetHost
      };
   }
}
