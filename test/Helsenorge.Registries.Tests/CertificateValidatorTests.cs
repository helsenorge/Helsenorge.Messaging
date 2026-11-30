/* 
 * Copyright (c) 2020-2024, Norsk Helsenett SF and contributors
 * See the file CONTRIBUTORS for details.
 * 
 * This file is licensed under the MIT license
 * available at https://raw.githubusercontent.com/helsenorge/Helsenorge.Messaging/master/LICENSE
 */

using System.Security.Cryptography;
using System;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using Helsenorge.Registries.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Helsenorge.Registries.Tests
{
    [TestClass]
    public class CertificateValidatorTests
    {
        private ILogger _logger;

        [TestInitialize]
        public void Setup()
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddLogging(loggingBuilder => loggingBuilder.AddDebug());
            var provider = serviceCollection.BuildServiceProvider();
            var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
            _logger = loggerFactory.CreateLogger<CertificateValidatorTests>();
        }

        [TestMethod]
        public void CertificateValidation_ArgumentNullException()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(null, X509KeyUsageFlags.NonRepudiation);
            Assert.AreEqual(CertificateErrors.Missing, error);
        }
        [TestMethod]
        public void CertificateValidation_None()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignature,
                X509KeyUsageFlags.NonRepudiation);
            // Since self signed, expect untrusted root. Then negate to test the other expected results
            Assert.IsTrue(error.HasFlag(CertificateErrors.UntrustedRoot));
            error &= ~CertificateErrors.UntrustedRoot;
            
            // Added RevokedUnknown as build server add this error
            Assert.IsTrue(error == CertificateErrors.None
                || error == CertificateErrors.RevokedUnknown);
        }
        [TestMethod]
        public void CertificateValidation_StartDate()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureInvalidStart,
                X509KeyUsageFlags.NonRepudiation);
            // Since self signed, expect untrusted root. Then negate to test the other expected results
            Assert.IsTrue(error.HasFlag(CertificateErrors.UntrustedRoot));
            error &= ~CertificateErrors.UntrustedRoot;
            
            // Added RevokedUnknown as build server add this error
            Assert.IsTrue(error == CertificateErrors.StartDate
                || error == (CertificateErrors.StartDate | CertificateErrors.RevokedUnknown));
        }
        [TestMethod]
        public void CertificateValidation_EndDate()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureInvalidEnd,
                X509KeyUsageFlags.NonRepudiation);
            // Since self signed, expect untrusted root. Then negate to test the other expected results
            Assert.IsTrue(error.HasFlag(CertificateErrors.UntrustedRoot));
            error &= ~CertificateErrors.UntrustedRoot;
            
            // Added RevokedUnknown as build server add this error
            Assert.IsTrue(error == CertificateErrors.EndDate
                || error == (CertificateErrors.EndDate | CertificateErrors.RevokedUnknown));
        }
        [TestMethod]
        public void CertificateValidation_Usage()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignature,
                X509KeyUsageFlags.KeyEncipherment);
            // Since self signed, expect untrusted root. Then negate to test the other expected results
            Assert.IsTrue(error.HasFlag(CertificateErrors.UntrustedRoot));
            error &= ~CertificateErrors.UntrustedRoot;
            
            // Added RevokedUnknown as build server add this error
            Assert.IsTrue(error == CertificateErrors.Usage
                || error == (CertificateErrors.Usage | CertificateErrors.RevokedUnknown));
        }
        [TestMethod]
        public void X509Certificate2Extensions_KeyUsage()
        {
            Assert.IsTrue(TestCertificates.CounterpartyPublicSignature.HasKeyUsage(X509KeyUsageFlags.NonRepudiation));
            Assert.IsFalse(TestCertificates.CounterpartyPublicSignature.HasKeyUsage(X509KeyUsageFlags.KeyEncipherment));
        }

        [TestMethod]
        public void CertificateValidation_Multiple()
        {
            var validator = new CertificateValidator(_logger);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureInvalidStart,
                X509KeyUsageFlags.KeyEncipherment);
            // Since self signed, expect untrusted root. Then negate to test the other expected results
            Assert.IsTrue(error.HasFlag(CertificateErrors.UntrustedRoot));
            error &= ~CertificateErrors.UntrustedRoot;
            
            // Added RevokedUnknown as build server add this error
            Assert.IsTrue(error == (CertificateErrors.StartDate | CertificateErrors.Usage)
                || error == (CertificateErrors.StartDate | CertificateErrors.Usage | CertificateErrors.RevokedUnknown));
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_SelfSigned_None()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var certificate = TestCertificates.CounterpartyPublicSignature;
            var error = validator.Validate(certificate, X509KeyUsageFlags.NonRepudiation,
                new X509Certificate2Collection(certificate));
            Assert.AreEqual(CertificateErrors.None, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_IssuedByCertificateAuthority_None()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var certificateAuthority = TestCertificates.CertificateAuthority;
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureIssuedBy(certificateAuthority),
                X509KeyUsageFlags.NonRepudiation, new X509Certificate2Collection(certificateAuthority));
            Assert.AreEqual(CertificateErrors.None, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_Multiple()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var certificate = TestCertificates.CounterpartyPublicSignatureInvalidStart;
            var error = validator.Validate(certificate, X509KeyUsageFlags.KeyEncipherment,
                new X509Certificate2Collection(certificate));
            Assert.AreEqual(CertificateErrors.StartDate | CertificateErrors.Usage, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_IssuerMissing_PartialChain()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var issuingCertificateAuthority = TestCertificates.CertificateAuthority;
            var unrelatedCertificateAuthority = TestCertificates.CertificateAuthority;
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureIssuedBy(issuingCertificateAuthority),
                X509KeyUsageFlags.NonRepudiation, new X509Certificate2Collection(unrelatedCertificateAuthority));
            Assert.AreEqual(CertificateErrors.PartialChain, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_SelfSignedNotInCollection_UntrustedRoot()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignature,
                X509KeyUsageFlags.NonRepudiation, new X509Certificate2Collection(TestCertificates.CertificateAuthority));
            Assert.AreEqual(CertificateErrors.UntrustedRoot, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_ForgedSignature_NotNone()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var trustedCertificateAuthority = TestCertificates.CertificateAuthority;
            var attackerCertificateAuthority = TestCertificates.CertificateAuthority;
            var forged = TestCertificates.CounterpartyPublicSignatureSignedBy(trustedCertificateAuthority, attackerCertificateAuthority);
            var error = validator.Validate(forged, X509KeyUsageFlags.NonRepudiation,
                new X509Certificate2Collection(trustedCertificateAuthority));
            Assert.AreNotEqual(CertificateErrors.None, error);
        }

        [TestMethod]
        public void CertificateValidation_SeparateValidationCerts_IssuerExpired_InvalidChain()
        {
            var validator = new CertificateValidator(_logger, useOnlineRevocationCheck: false);
            var certificateAuthority = TestCertificates.ExpiredCertificateAuthority;
            var error = validator.Validate(TestCertificates.CounterpartyPublicSignatureSignedBy(certificateAuthority, certificateAuthority),
                X509KeyUsageFlags.NonRepudiation, new X509Certificate2Collection(certificateAuthority));
            Assert.IsTrue(error.HasFlag(CertificateErrors.InvalidChain));
        }

        [TestMethod]
        public void CertificateValidator_DefaultUrlRetrievalTimeout_Is30Seconds()
        {
            var validator = new CertificateValidator(_logger);
            Assert.AreEqual(TimeSpan.FromSeconds(30), GetUrlRetrievalTimeout(validator));
        }

        [TestMethod]
        public void CertificateValidator_CustomUrlRetrievalTimeout_IsApplied()
        {
            var timeout = TimeSpan.FromSeconds(5);
            var validator = new CertificateValidator(_logger, urlRetrievalTimeout: timeout);
            Assert.AreEqual(timeout, GetUrlRetrievalTimeout(validator));
        }

        private static TimeSpan GetUrlRetrievalTimeout(CertificateValidator validator)
        {
            var field = typeof(CertificateValidator).GetField("_urlRetrievalTimeout", BindingFlags.NonPublic | BindingFlags.Instance);
            return (TimeSpan)field.GetValue(validator);
        }
    }
}
