// <copyright file="CompositionRoot.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Esrp Prs Authen Thumbprint

namespace ES.Build.Signing.Library;
using System;

/// <summary>
/// Creates shared objects used in the library. 
/// </summary>
public class CompositionRoot
{
    private ProcessHelper ProcessHelper { get; set; }
    private SignCertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; set; }

    /// <summary>
    /// Gets the EsrpSigner used for signing.
    /// </summary>
    public EsrpSigner EsrpSigner { get; private set; }

    /// <summary>
    /// Gets the ScenarioProvider used for providing scenarios.
    /// </summary>
    public ScenarioProvider ScenarioProvider { get; private set; }

    /// <summary>
    /// Gets the CertificateInfoProvider used for providing certificate information.
    /// </summary>
    public CertificateInfoProvider CertificateInfoProvider { get; private set; }

    /// <summary>
    /// Gets the PrsIdProvider used for providing PRS IDs.
    /// </summary>
    public PrsIdProvider PrsIdProvider { get; private set; }

    /// <summary>
    /// Gets the SigningTelemetry used for telemetry.
    /// </summary>
    public ISigningTelemetry SigningTelemetry { get; private set; }

    /// <summary>
    /// Gets the AuthenticodeFlightSign used for flight signing.
    /// </summary>
    public IAuthenticodeFlightSign AuthenFlightSign { get; private set; }

    /// <summary>
    /// Gets the AuthenticodeTestSign.
    /// </summary>
    public IAuthenticodeTestSign AuthenTestSign { get; private set; }

    /// <summary>
    /// Gets the AuthenticodeReleaseSign.
    /// </summary>
    public IAuthenticodeReleaseSign AuthenReleaseSign { get; private set; }

    /// <summary>
    /// Gets the AllowListVerifier used for verifying the allow list.
    /// </summary>
    public AllowListVerifier AllowListVerifier { get; private set; }

    /// <summary>
    /// Gets the SignInfoFactory used for creating sign info.
    /// </summary>
    public ISignInfoFactory SignInfoFactory { get; private set; }

    /// <summary>
    /// Gets the RelativePathProvider used for providing relative paths.
    /// </summary>
    public RelativePathProvider RelativePathProvider { get; private set; }

    /// <summary>
    /// Gets the ScenarioFilterProvider used for filtering scenarios.
    /// </summary>
    public IScenarioFilterProvider ScenarioFilterProvider { get; private set; }

    /// <summary>
    /// Gets the DeferredSign used for deferred signing.
    /// </summary>
    public IDeferredSign DeferredSign { get; private set; }

    /// <summary>
    /// Gets the StrongNameTestSign used for strong name test signing.
    /// </summary>
    public IStrongNameTestSign StrongNameTestSign { get; private set; }

    /// <summary>
    /// Gets the StrongNameReleaseSign used for strong name release signing.
    /// </summary>
    public IStrongNameReleaseSign StrongNameReleaseSign { get; private set; }

    /// <summary>
    /// Gets the ThumbprintProvider used for providing thumbprints.
    /// </summary>
    public IThumbprintProvider ThumbprintProvider { get; private set; }


#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    public CompositionRoot()
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    {
        SigningTelemetry = new SigningTelemetry();
    }

    /// <summary>
    /// Initializes the variables so that it is ready to be consumed.
    /// </summary>
    public void Initialize()
    {
        if (Variables.CertificateInfoFolderPath is null)
        {
            throw new SignerException($"Cannot {nameof(Initialize)} {nameof(CompositionRoot)}, {nameof(Variables.CertificateInfoFolderPath)} is not defined.");
        }
        if (Variables.EsrpFailedLogPath is null)
        {
            throw new SignerException($"Cannot {nameof(Initialize)} {nameof(CompositionRoot)}, {nameof(Variables.EsrpFailedLogPath)} is not defined.");
        }
        if (Variables.EsrpPerformanceLogPath is null)
        {
            throw new SignerException($"Cannot {nameof(Initialize)} {nameof(CompositionRoot)}, {nameof(Variables.EsrpPerformanceLogPath)} is not defined.");
        }
        if (Variables.EsrpDefaultConfig is null)
        {
            throw new SignerException($"Cannot {nameof(Initialize)} {nameof(CompositionRoot)}, {nameof(Variables.EsrpDefaultConfig)} is not defined.");
        }

        ScenarioProvider = new(Variables.ScenariosFilePath ?? string.Empty);
        EkuValueProvider ekuValueProvider = new(Variables.EkuValuesFilePath);
        CertificateInfoProvider = new(ekuValueProvider, Variables.CertificateInfoFolderPath);
        PrsIdProvider = new();
        ProcessHelper = new();
        
        CertificateFileAndStoreWrapper = new();
        EsrpSigner = new(ProcessHelper, SigningTelemetry, CertificateFileAndStoreWrapper, Variables.EsrpFailedLogPath, Variables.EsrpPerformanceLogPath, Variables.EsrpDefaultConfig);

        SignTool signTool = new(ProcessHelper, SigningTelemetry, EsrpSigner, new ThumbprintProvider(CertificateFileAndStoreWrapper),new ToolWrapperFactory());
        AuthenTestSign = signTool;
        AuthenFlightSign = signTool;
        PrsSign prsSign = new(EsrpSigner);
        AuthenReleaseSign = prsSign;
        AllowListVerifier = new AllowListVerifier(Variables._NTTREE);
        RelativePathProvider = new(Variables.RootPrefixes ?? [], Variables.InstrumentationPrefixes ?? []);
        SignInfoFactory = new SignInfoFactory(RelativePathProvider);
        ScenarioFilterProvider = new BranchScenarioFilterProvider();
        DeferredSign = new DeferredSign(Variables.SigningFilterOptionsFilePath);
        
        IKeyPathProvider pathProvider = new RazzleKeyPathProvider(Variables.VersionsFilePath ?? string.Empty,
            Variables.KeyFileSearchPaths ?? [], Variables.WindowsAlternateKey ?? string.Empty);

        ISnPathProvider snPathProvider = new RazzleSnPathProvider();
        IStrongNameTestVerifier testVerifier = new SnVerifier(ProcessHelper, snPathProvider);
        StrongNameTestSign = new StrongNameTestSigner(pathProvider,ProcessHelper,testVerifier,SigningTelemetry,snPathProvider);
        StrongNameReleaseSign = prsSign;

        ThumbprintProvider = new ThumbprintProvider(CertificateFileAndStoreWrapper);
    }
}