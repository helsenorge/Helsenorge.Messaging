/* 
 * Copyright (c) 2020-2024, Norsk Helsenett SF and contributors
 * See the file CONTRIBUTORS for details.
 * 
 * This file is licensed under the MIT license
 * available at https://raw.githubusercontent.com/helsenorge/Helsenorge.Messaging/master/LICENSE
 */

using System;
using System.Security.Cryptography.X509Certificates;

namespace Helsenorge.Registries.Tests
{
    /// <summary>
    /// THese certificates are not use, they have only been generated for test purposes
    /// </summary>
    internal static class TestCertificates
    {
        public static X509Certificate2 CounterpartyPublicSignature
        {
            get
            {
                var notBefore = DateTime.Now.AddDays(-1);
                var notAfter = DateTime.Now.AddDays(1);
                var keyUsage = X509KeyUsageFlags.NonRepudiation;
                var testCertificate =
                    CertificateGenerator.GenerateSelfSignedCertificate("Test Certificate", notBefore, notAfter,
                        keyUsage);
                return testCertificate;
            }
        }

        public static X509Certificate2 CounterpartyPublicSignatureInvalidStart
        {
            get
            {
                var notBefore = DateTime.Now.AddDays(1);
                var notAfter = DateTime.Now.AddDays(2);
                var keyUsage = X509KeyUsageFlags.NonRepudiation;
                var testCertificate =
                    CertificateGenerator.GenerateSelfSignedCertificate("Test Certificate", notBefore, notAfter,
                        keyUsage);
                return testCertificate;
            }
        }

        public static X509Certificate2 CounterpartyPublicSignatureInvalidEnd
        {
            get
            {
                var notBefore = DateTime.Now.AddDays(-2);
                var notAfter = DateTime.Now.AddDays(-1);
                var keyUsage = X509KeyUsageFlags.NonRepudiation;
                var testCertificate =
                    CertificateGenerator.GenerateSelfSignedCertificate("Test Certificate", notBefore, notAfter,
                        keyUsage);
                return testCertificate;
            }
        }

        public static X509Certificate2 CertificateAuthority
        {
            get
            {
                var notBefore = DateTime.Now.AddDays(-10);
                var notAfter = DateTime.Now.AddDays(10);
                var testCertificate =
                    CertificateGenerator.GenerateCertificateAuthority("Test Certificate Authority", notBefore, notAfter);
                return testCertificate;
            }
        }

        public static X509Certificate2 CounterpartyPublicSignatureIssuedBy(X509Certificate2 issuer)
        {
            var notBefore = DateTime.Now.AddDays(-1);
            var notAfter = DateTime.Now.AddDays(1);
            var keyUsage = X509KeyUsageFlags.NonRepudiation;
            var testCertificate =
                CertificateGenerator.GenerateCertificateIssuedBy("Test Certificate", issuer, notBefore, notAfter,
                    keyUsage);
            return testCertificate;
        }

        public static X509Certificate2 ExpiredCertificateAuthority
        {
            get
            {
                var notBefore = DateTime.Now.AddDays(-20);
                var notAfter = DateTime.Now.AddDays(-10);
                return CertificateGenerator.GenerateCertificateAuthority("Test Certificate Authority", notBefore, notAfter);
            }
        }

        public static X509Certificate2 CounterpartyPublicSignatureSignedBy(X509Certificate2 namedIssuer, X509Certificate2 signer)
        {
            var notBefore = DateTime.Now.AddDays(-1);
            var notAfter = DateTime.Now.AddDays(1);
            return CertificateGenerator.GenerateCertificateSignedBy("Test Certificate", namedIssuer, signer, notBefore, notAfter,
                X509KeyUsageFlags.NonRepudiation);
        }
    }
}
