// ----------------------------------------------------------------------------------------
// <copyright file="RazzleBuilder.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Autofac;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The builders for the Build.Signing.Razzle project
    /// </summary>
    public static class RazzleBuilder
    {
        /// <summary>
        /// Registers Build.Signing.Razzle implementations to the given container
        /// </summary>
        public static ContainerBuilder RegisterRazzle(ref ContainerBuilder container)
        {
            container.RegisterType<AllowListVerifier>().As<IAllowListVerifier>().WithParameter(new TypedParameter(typeof(string), Settings.Default.BinaryRoot));
            container.RegisterType<AkvCertInstaller>().As<IAkvCertInstaller>();
            container.RegisterType<BranchNameProvider>().As<IBranchNameProvider>();
            container.RegisterType<BranchScenarioFilterProvider>().As<IScenarioFilterProvider>();
            container.RegisterType<BuildConfigProvider>().As<IBuildConfigProvider>().WithParameter(new TypedParameter(typeof(IEnumerable<string>),
                Settings.Default.BuildConfigs.Cast<string>().Select(config => { return Environment.ExpandEnvironmentVariables(config); })))
                .SingleInstance(); // This is a singleton since we only want to parse the build config file once
            container.RegisterType<CertificateFileAndStoreWrapper>().As<ICertificateFileAndStoreWrapper>();
            container.RegisterType<CertificateInfoProvider>().As<ICertificateInfoProvider>().WithParameters(new List<NamedParameter> 
            {
                new NamedParameter("certificateInfoFolder", Settings.Default.CertificateInfoFolderPath),
                new NamedParameter("testCertificatesFolder", Settings.Default.TestCertificatesFolderPath),
                new NamedParameter("updatedCertificateInfoFolder", Settings.Default.UpdatedCertificateInfoFolderPath),
                new NamedParameter("updatedCertificateInfoFolderAlt", Settings.Default.UpdatedCertificateInfoFolderPathAlt),
            });
            container.RegisterType<DeferredSign>().As<IDeferredSign>().WithParameter(new TypedParameter(typeof(string), Settings.Default.SigningFilterOptionsFilePath));
            container.RegisterType<DomainInfo>().As<IDomainInfo>();
            container.RegisterType<EkuValueProvider>().As<IEkuValueProvider>().WithParameter(new TypedParameter(typeof(string), Settings.Default.EkuValuesFilePath));
            container.RegisterType<EsrpSigner>().As<IAuthenticodeEsrpSign>().WithParameters(new List<NamedParameter>
            {
                new NamedParameter("esrpFailedLogPath", Environment.ExpandEnvironmentVariables(Settings.Default.EsrpFailedLogPath)),
                new NamedParameter("esrpPerformanceLogPath", Environment.ExpandEnvironmentVariables(Settings.Default.EsrpPerformanceLogPath)),
                new NamedParameter("esrpConfigPath", Environment.ExpandEnvironmentVariables(Settings.Default.EsrpDefaultConfig))
            });
            container.RegisterType<FlightIDMappingProvider>().As<IFlightIDMappingProvider>().WithParameters(new List<NamedParameter>
            {
                new NamedParameter("flightIDMappingFilePath", Settings.Default.FlightIDMappingPath),
                new NamedParameter("flightCertificateFolder", Settings.Default.FlightCertLocation)
            });
            container.RegisterType<LoadedCertificateInfoProvider>().As<ILoadedCertificateInfoProvider>();
            container.RegisterType<PrsIdProvider>().As<IPrsIdProvider>();
            container.RegisterType<PrsSign>().As<IAuthenticodeReleaseSign>();
            container.RegisterType<PrsSign>().As<IStrongNameReleaseSign>();
            container.RegisterType<RazzleKeyPathProvider>().As<IKeyPathProvider>().WithParameters(new List<NamedParameter>
            {
                new NamedParameter("versionsFilePath", Settings.Default.VersionsFilePath),
                new NamedParameter("keySearchPaths", Settings.Default.KeyFileSearchPaths.Cast<string>()),
                new NamedParameter("windowsAlternateKey", Settings.Default.WindowsAlternateKey)
            });
            container.RegisterType<RazzleSigningToolsPathProvider>().As<ISigningToolsPathProvider>();
            container.RegisterType<RazzleUrtRunPathProvider>().As<IUrtRunPathProvider>();
            container.RegisterType<RelativePathProvider>().As<IRelativePathProvider>().WithParameters(new List<NamedParameter>
            {
                new NamedParameter("rootPrefixes", Settings.Default.RootPrefixes.Cast<string>()),
                new NamedParameter("instrumentationPrefixes", Settings.Default.InstrumentationPrefixes.Cast<string>())
            });
            container.RegisterType<ScenarioHandleFactory>().As<IScenarioHandleFactory>();
            container.RegisterType<ScenarioProvider>().As<IScenarioProvider>().WithParameters(new List<NamedParameter>
            {
                new NamedParameter("scenariosFilePath", Settings.Default.ScenariosFilePath)
            });
            container.RegisterType<SignInfoFactory>().As<ISignInfoFactory>();
            container.RegisterType<SigningTelemetry>().As<ISigningTelemetry>()
                .SingleInstance();
            container.RegisterType<SignTool>().As<IAuthenticodeTestSign>();
            container.RegisterType<SignTool>().As<IAuthenticodeFlightSign>();
            container.RegisterType<SnVerifier>().As<IStrongNameTestVerifier>();
            container.RegisterType<ToolWrapperBase>().As<IToolWrapper>();
            container.RegisterType<CoseToolWrapper>().As<ICoseToolWrapper>();
            container.RegisterType<CoseEmbedToolWrapper>().As<ICoseEmbedToolWrapper>();
            container.RegisterType<VsixToolWrapper>().As<IVsixToolWrapper>();
            container.RegisterType<NugetToolWrapper>().As<INugetToolWrapper>();
            container.RegisterType<SignToolWrapper>().As<ISignToolWrapper>();

            container.RegisterType<StrongNameTestSigner>().As<IStrongNameTestSign>();
            container.RegisterType<TestCertificatePasswordProvider>().As<ITestCertificatePasswordProvider>()
                .WithParameter(new TypedParameter(typeof(string), @"%OSBuildBranchConfig%\signing\CertificateFiles\TestCertificatePasswordFiles"));
            container.RegisterType<ThumbprintProvider>().As<IThumbprintProvider>();
            // ProcessExectutor is not inside Build.Signing.Razzle, but its pattern is close enough to the rest of Build.Signing.Razzle to put the registration here instead of Client or Build.Signing
            container.RegisterType<ProcessExecutorImpl>().As<IProcessExecutor>();

            return container;
        }
    }
}