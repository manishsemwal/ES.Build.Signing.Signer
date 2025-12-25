// <copyright file="ToolWrapperBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Abstract class for tools operation (Cose, Vsix, Sign, Nuget)
/// </summary>
public abstract class ToolWrapperBase(ISigningTelemetry signingTelemetry) : IToolWrapper
{
    protected ISigningTelemetry SigningTelemetry { get; } = signingTelemetry ?? throw new ArgumentNullException(nameof(signingTelemetry));

    /// <summary>
    /// A CertificateInfo that specifies the certificate to sign with.
    /// </summary>
    public CertificateInfo? CertInfo { get; set; }

    /// <summary>
    /// A ScenarioHandle that specifies the signing scenario.
    /// </summary>
    public ScenarioHandle? Handle { get; set; }

    /// <summary>
    /// The name of the tool to test sign with.
    /// </summary>
    public abstract string ToolName { get; }

    /// <summary>
    /// The full path to the tool.
    /// </summary>
    public abstract string ToolPath { get; }

    /// <summary>
    /// The actual thumbprint of the current certificate, which may differ from what is specified in CertInfo.
    /// </summary>
    public string? Thumbprint { get; set; }

    /// <summary>
    /// The trace function to use for informational messages.
    /// </summary>
    public virtual Action<string> TraceFunction => Log.Info;

    /// <summary>
    /// Identifies whether signing failed due to a certificate missing from the current Certificate Store.
    /// </summary>
    /// <param name="result">The result of a signing attempt.</param>
    /// <returns>True if the target certificate was missing from the store.</returns>
    public virtual bool IsCertStoreError(ProcessHelperResult result) => false;

    /// <summary>
    /// Override in a derived class to add any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
    /// </summary>
    /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
    /// <param name="thumbprint">A string containing the thumbprint of the certificate.</param>
    /// <param name="storeName">The name of the certificate store to use.</param>
    public virtual void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName)
    { }

    /// <summary>
    /// Override in a derived class to clean up any cert-specific files and objects created by the Prepare method.
    /// </summary>
    public virtual void Cleanup()
    { }

    /// <summary>
    /// Generates the command arguments for test signing files.
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <returns>A string containing the command line arguments.</returns>
    public abstract string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature);

    /// <summary>
    /// Gets the fully expanded version of a tool path and validates that the tool exists.
    /// </summary>
    /// <param name="toolPath">The path to the tool, which may contain environment variables</param>
    /// <returns>The expanded version of the path</returns>
    /// <exception cref="FileNotFoundException">The tool was not found.</exception>
    public static string GetFullToolPath(string? toolPath)
    {
        ArgumentNullException.ThrowIfNull(toolPath);
        string fullPath = toolPath;

        return !RetryFileHelper.FileExists(fullPath)
            ? throw new FileNotFoundException($"A required signing tool could not be found: {fullPath}")
            : fullPath;
    }
}