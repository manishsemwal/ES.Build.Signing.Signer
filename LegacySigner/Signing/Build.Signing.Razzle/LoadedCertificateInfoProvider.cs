// ----------------------------------------------------------------------------------------
// <copyright file="LoadedCertificateInfoProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Internal.Windows.Tools.Build.Utilities;
    using Properties;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// A provider class for LoadedCertificateInfo
    /// </summary>
    public sealed class LoadedCertificateInfoProvider : ILoadedCertificateInfoProvider
    {
        string RootCertificateLoadedCertInfoPath { get; }
        string IntermediateCertificateLoadedCertInfoPath { get; }

        Tuple<StoreName, StoreLocation> TestCertificatesStorePair { get; }

        private ICertificateInfoProvider CertificateInfoProvider { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="LoadedCertificateInfoProvider"/> class.
        /// </summary>
        public LoadedCertificateInfoProvider(
            ICertificateInfoProvider certificateInfoProvider)
        {
            RootCertificateLoadedCertInfoPath = Environment.ExpandEnvironmentVariables(Settings.Default.RootCertificatesLoadedCertificateInfoPath);
            IntermediateCertificateLoadedCertInfoPath = Environment.ExpandEnvironmentVariables(Settings.Default.IntermediateCertificatesLoadedCertificateInfoPath);
            TestCertificatesStorePair = new Tuple<StoreName, StoreLocation>
                                            ((StoreName)Enum.Parse(typeof(StoreName), Settings.Default.TestCertificatesStoreName),
                                                (StoreLocation)Enum.Parse(typeof(StoreLocation), Settings.Default.TestCertificatesStoreLocation));

            CertificateInfoProvider = certificateInfoProvider;
        }

        /// <summary>
        /// Gets the LoadedCertificateInfos described by the given json file
        /// </summary>
        /// <param name="jsonFilePath">Path to the json file describing the LoadedCertificateInfos</param>
        /// <returns>The LoadedCertificateInfos described by the json</returns>
        public List<LoadedCertificateInfo> GetLoadedCertificateInfos(string jsonFilePath)
        {
            if (!LongFile.Exists(jsonFilePath))
            {
                string errorMessage = string.Format(CultureInfo.InvariantCulture, "Unable to find LoadedCertificateInfo file: '{0}'", jsonFilePath);
                throw new System.IO.FileNotFoundException(errorMessage);
            }

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            LoadedCertificateInfo[] deserializedList = { };

            // Load the data from the json
            try
            {
                string loadedCertificateInfosText = LongFile.ReadAllText(jsonFilePath);
                deserializedList = Newtonsoft.Json.JsonConvert.DeserializeObject<LoadedCertificateInfo[]>(loadedCertificateInfosText);
            }
            catch (Exception e)
            {
                throw new InvalidDataException($"Failed to read or deserialize {jsonFilePath}", e);
            }

            stopwatch.Stop();
            Tracer.TraceInformation(FormattableString.Invariant($"Read {deserializedList.Count()} certificate infos from {jsonFilePath} in {stopwatch.ElapsedMilliseconds} ms"));

            // Return the List
            return deserializedList.ToList();
        }

        /// <summary>
        /// Gets the LoadedCertificateInfos for the root certificates
        /// </summary>
        public List<LoadedCertificateInfo> GetLoadedCertificateInfosForRootCertificates()
        {
            return GetLoadedCertificateInfos(RootCertificateLoadedCertInfoPath);
        }

        /// <summary>
        /// Gets the LoadedCertificateInfos for the intermediate certificates
        /// </summary>
        public List<LoadedCertificateInfo> GetLoadedCertificateInfosForIntermediateCertificates()
        {
            return GetLoadedCertificateInfos(IntermediateCertificateLoadedCertInfoPath);
        }

        /// <summary>
        /// Gets the LoadedCertificateInfos for the test certificates
        /// </summary>
        public List<LoadedCertificateInfo> GetLoadedCertificateInfosForTestCertificates()
        {
            List<LoadedCertificateInfo> toReturn = new List<LoadedCertificateInfo>();
            foreach (CertificateInfo certInfo in CertificateInfoProvider.GetAllCertificateInfos())
            {
                LoadedCertificateInfo newLoadedCertInfo = new LoadedCertificateInfo();

                newLoadedCertInfo.CertificatePath = certInfo.TestCertificateDetails.CertificateFilePath;
                newLoadedCertInfo.Thumbprint = certInfo.TestCertificateDetails.Thumbprint;
                newLoadedCertInfo.StoreName = TestCertificatesStorePair.Item1;
                newLoadedCertInfo.StoreLocation = TestCertificatesStorePair.Item2;

                toReturn.Add(newLoadedCertInfo);
            }

            return toReturn;
        }
    }
}