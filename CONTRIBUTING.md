# Contributing to ES.Build.Signing.Signer

Welcome and thank you for your interest in contributing to the ES Windows Build Signing Tools! This guide will help you get started with developing, testing, and contributing to this repository.

## Table of Contents

- [Prerequisites](#prerequisites)
- [Getting Started](#getting-started)
  - [Enlisting in the Repository](#enlisting-in-the-repository)
  - [Setting Up Your Development Environment](#setting-up-your-development-environment)
- [Building the Solution](#building-the-solution)
- [Running Tests](#running-tests)
  - [Unit Tests](#unit-tests)
  - [Integration Tests](#integration-tests)
- [Authoring Tests](#authoring-tests)
- [Code Standards and Best Practices](#code-standards-and-best-practices)
- [Pull Request Guidelines](#pull-request-guidelines)
- [Project Structure](#project-structure)
- [Additional Resources](#additional-resources)

---

## Prerequisites

Before you begin, ensure you have the following installed:

- **Visual Studio 2022 or later** with .NET desktop development workload
- **.NET 10.0 SDK** (specified in `global.json`)
- **PowerShell 7+** (for running scripts)
- **Git** for version control
- **Azure CLI** (for integration tests that require Azure Key Vault access)
- **Azure Az PowerShell Module** (for certificate-related scripts)


---

## Getting Started

### Enlisting in the Repository

1. **Clone the repository:**

   ```powershell
   git clone https://dev.azure.com/microsoft/OS/_git/ES.Build.Signing.Signer
   cd ES.Build.Signing.Signer
   ```

2. **Verify your .NET SDK version:**

   ```powershell
   dotnet --version
   ```

   Ensure it matches the version specified in `global.json` (10.0.x or later).

### Setting Up Your Development Environment

1. **Open the solution in Visual Studio:**

   ```powershell
   .\ES.Build.Signing.sln
   ```

2. **Restore NuGet packages:**

   Visual Studio will automatically restore packages on solution load. To manually restore:

   ```powershell
   dotnet restore
   ```

3. **Install authentication certificates (for integration tests):**

   Run the following script in **administrator mode** to install the required authentication certificates:

   ```powershell
   .\Scripts\ImportAuthCertificate.ps1
   ```

   This script:
   - Connects to Azure Key Vault `es-dev-staging-auth`
   - Downloads the `SignCertInstaller-IntegrationTests-SSL` certificate
   - Installs it to `Cert:\CurrentUser\My`

   **Note:** You must have Azure access and be authenticated via `Connect-AzAccount` first. On SAW, ensure Az module is installed via `Install-AzModuleOnSAW.ps1`.

---

## Building the Solution

### Building in Visual Studio

1. Open `ES.Build.Signing.sln` in Visual Studio 2022+
2. Select **Build > Build Solution** (or press `Ctrl+Shift+B`)

### Building via Command Line

Build the entire solution:

```powershell
dotnet build ES.Build.Signing.sln -c Release
```

Build specific projects:

```powershell
# Build Signer (TarValon)
dotnet build TarValon\TarValon.csproj -c Release

# Build BootstrapCerts (Aridhol)
dotnet build BootstrapCerts\Exe\BootstrapCerts\BootstrapCerts.csproj -c Release

# Build SignCertInstaller (Malkier)
dotnet build SignCertInstaller\Exe\SignCertInstaller\SignCertInstaller.csproj -c Release
```

### Build Configuration

- **Platform:** x64 (all projects target x64 only)
- **Target Framework:** .NET 10.0 for most projects, .NET 8.0 for KeyVaultObserver
- **Configuration:** Debug or Release
- **Output:** Binaries are placed in `bin\{Configuration}\{TargetFramework}\`

---

## Running Tests

The solution uses **MSTest** as the testing framework. Tests can be run in Visual Studio Test Explorer or via the command line.

### Unit Tests

#### Running All Tests in Visual Studio

1. Open **Test Explorer** (Test > Test Explorer)
2. Click **Run All Tests** or press `Ctrl+R, A`

#### Running Tests via Command Line

Run all tests:

```powershell
dotnet test ES.Build.Signing.sln -c Release --no-build
```

Run tests for a specific project:

```powershell
# Test ES.Build.Certificates
dotnet test ES.Build.Certificates.Tests\ES.Build.Certificates.Tests.csproj -c Release --no-restore

# Test Signer
dotnet test ES.Build.Signing.Signer.Tests\ES.Build.Signing.Signer.Tests.csproj -c Release --no-restore

# Test SignCertInstaller
dotnet test SignCertInstaller\Tests\SignCertInstaller.Tests\SignCertInstaller.Tests.csproj -c Release --no-restore
```

Run tests with verbose output:

```powershell
dotnet test -c Release --verbosity normal
```

### Integration Tests

Some tests require Azure Key Vault access and valid certificates:

1. **Install required certificates** (as described in [Setting Up Your Development Environment](#setting-up-your-development-environment))
2. **Authenticate to Azure:**

   ```powershell
   Connect-AzAccount
   ```

3. **Run integration tests:**

   Integration tests are typically marked with `[PipelineTestClass]` or require specific setup. They run automatically in the CI/CD pipeline but can be run locally if you have the required certificates.

### Test Organization

- **Unit Tests:** Fast, isolated tests that don't require external dependencies
- **Integration Tests:** Tests that interact with Azure Key Vault, ESRP services, or require installed certificates
- **Pipeline Tests:** Tests marked with `[PipelineTestClass]` that run in CI/CD pipelines

---

## Authoring Tests

### Test Structure

All test classes should follow these conventions:

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace YourProject.Tests;

[TestClass]
public sealed class YourFeatureTests : TestBase
{
    [TestInitialize]
    public void TestInitialize()
    {
        // Setup code before each test
    }

    [TestMethod]
    public void MethodName_Scenario_ExpectedBehavior()
    {
        // Arrange
        var sut = new SystemUnderTest();

        // Act
        var result = sut.DoSomething();

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedValue, result.Value);
    }

    [TestCleanup]
    public void TestCleanup()
    {
        // Cleanup code after each test
    }
}
```

### Test Naming Convention

Use the pattern: `MethodName_Scenario_ExpectedBehavior`

Examples:
- `GenerateCertificateSubmissions_EmptyCertList_ThrowsArgumentException`
- `SignToolCanUseTemplateName_Test`
- `BadCertificateInfosFail_Test`

### Class-Level Setup and Teardown

For tests requiring shared setup:

```csharp
[TestClass]
public sealed class IntegrationTests
{
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // One-time setup for all tests in the class
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        // One-time cleanup after all tests complete
    }
}
```

### Pipeline-Specific Tests

For tests that should only run in CI/CD:

```csharp
[PipelineTestClass]
public sealed class CoseSignerTests : CoseSignerBaseTests
{
    // Tests that require full pipeline environment
}
```

### Test Best Practices

1. **Isolate tests:** Each test should be independent and not rely on other tests
2. **Use meaningful assertions:** Include helpful messages in assertions
3. **Clean up resources:** Use `TestCleanup` or `using` statements to clean up certificates, files, etc.
4. **Mock external dependencies:** Use interfaces and mocking for external services
5. **Test both success and failure paths:** Include negative test cases
6. **Keep tests fast:** Unit tests should complete in milliseconds
7. **Use descriptive test names:** Make it clear what's being tested and expected

### Example Test Pattern

```csharp
[TestMethod]
public void CertificateRequestHelper_GenerateSubmission_CreatesValidRequest()
{
    // Arrange
    RemoveTestCertificates([CertEnrollReqStore]);
    var certInfo = TestCertInfoProvider.GetCertificateInfo("TestCert");

    try
    {
        // Act
        ICertificateRequestSubmission submission = 
            CertificateRequestHelper.GenerateCertificateSubmission(certInfo, "Test Comment");

        // Assert
        Assert.IsNotNull(submission);
        Assert.IsNotNull(submission.Request);
        Assert.AreEqual(certInfo.Name, submission.CertificateInfo.Name);
    }
    finally
    {
        // Cleanup
        RemoveTestCertificates([CertEnrollReqStore]);
    }
}
```

---

## Code Standards and Best Practices

Please adhere to the [Build Tools Coding Standards](https://osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices) and review the [Code Review Best Practices](https://osgwiki.com/wiki/CodEx_Code_Review_Best_Practices).

### Key Standards

1. **Sealed by default:** Make classes `sealed` unless designed for inheritance
2. **Nullable reference types:** All projects have nullable reference types enabled
3. **Use absolute paths:** Always use absolute file paths, never relative paths
4. **LongPath APIs:** Use `LongPath` and `LongFile` for all file operations
5. **Error handling:** Use strongly typed exceptions with specific error codes
6. **Telemetry:** Emit telemetry on all errors and important operations
7. **Retry logic:** Implement retry logic for file I/O and external service calls
8. **Parameter validation:** Validate all public method parameters
9. **XML documentation:** Add XML documentation comments to all public APIs
10. **Interface-based design:** Use interfaces for testability

### Code Style

- **Naming:** Follow standard C# naming conventions (PascalCase for public members, camelCase for private)
- **Formatting:** Use Visual Studio's default C# formatting
- **Comments:** Comment complex logic and business rules; avoid obvious comments
- **Constants:** Define magic numbers and strings as named constants

### Example Code Pattern

```csharp
/// <summary>
/// Executes a process with retry logic and telemetry.
/// </summary>
/// <param name="executablePath">Absolute path to the executable.</param>
/// <param name="arguments">Command line arguments.</param>
/// <returns>Process execution result.</returns>
public sealed class ProcessExecutor : IProcessExecutor
{
    private readonly ISigningTelemetry _telemetry;

    public ProcessExecutor(ISigningTelemetry telemetry)
    {
        _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
    }

    public async Task<ProcessResult> ExecuteAsync(string executablePath, string arguments)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            throw new ArgumentException("Executable path cannot be null or empty", nameof(executablePath));

        try
        {
            var result = await RetryHelper.ExecuteWithRetryAsync(
                async () => await ExecuteProcessInternalAsync(executablePath, arguments),
                maxRetries: 3);

            _telemetry.LogToolInvocation(executablePath, result.ExitCode, result.Duration);
            return result;
        }
        catch (Exception ex)
        {
            _telemetry.LogError($"Process execution failed: {executablePath}", ex);
            throw;
        }
    }
}
```

---

## Pull Request Guidelines

### Before Submitting a PR

1. **Create a feature branch** from `main`:
   ```powershell
   git checkout -b users/yourname/feature-description
   ```

2. **Make your changes** following code standards

3. **Build successfully:**
   ```powershell
   dotnet build ES.Build.Signing.sln -c Release
   ```

4. **Run and pass all tests:**
   ```powershell
   dotnet test ES.Build.Signing.sln -c Release --no-build
   ```

5. **Add tests** for new functionality or bug fixes

6. **Update documentation** if needed

### PR Title Format

Based on analysis of recent PRs, use concise, descriptive titles with optional emoji prefixes:

**Feature PRs:**
- `🔑🏭 PQC Certificate Generation Support`
- `📃➕🔑 [CertificateRequester] Local Certificate Merging`
- `📃🔑☁️ Add PKITA Gateway Client Options`

**Fix PRs:**
- `🤏 Fixed timeout passing`
- `Fixing Unit Test (maybe)`
- `Updated ESRPClient (to v1.2.162) that has the hang fixes`

**Configuration PRs:**
- `Enabled 'InstallDynamicCertChains' in AKV configs`
- `Updated Signing-App-Refresher.yml to use binskim 4.3.1`

**Common Emoji Prefixes (Optional):**
- 🔑 - Certificate/Security related
- 📃 - Configuration/Documentation
- 🤏 - Small fix/tweak
- 🏭 - Build/Pipeline
- 🛠️ - Tooling changes
- 🐦‍⬛ - Key rotation/updates

### PR Description Template

Use the PR template automatically provided (see `pull_request_template.md`):

```markdown
# Issue
Explain **why** we're making this change. Why did we have an issue? Or why did we need new code?

# Change Details
Please include a summary of **what** was changed.

# Validation
Explain how you tested your code.

# Documentation
Explain how someone can learn and reason about this code. Add links to relevant wiki page(s).

# Checklist:
- [ ] My code follows the [Coding Standards](https://osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices)
- [ ] I have read and understand the [Code Review Best Practices](https://osgwiki.com/wiki/CodEx_Code_Review_Best_Practices)
- [ ] I have commented my code, particularly in hard-to-understand areas
- [ ] I have added tests that prove my fix is effective or that my feature works
- [ ] New and existing unit tests pass locally with my changes
- [ ] Documentation changes were necessary and have been made
- [ ] Breaking change notices were necessary and have been sent
```

### PR Best Practices from Recent History

Based on recent merged PRs, here's the general pattern:

1. **Clear categorization:** PRs often include "PR Classification" and "PR Summary" sections (auto-generated by PR Copilot)

2. **Related work items:** Always link to Azure DevOps work items:
   ```markdown
   Related work items: #60250920
   ```

3. **Detailed file changes:** List the files changed and what was modified:
   ```markdown
   - **`CertificateRequestHelper.cs`**: Added new methods for MLDsa support
   - **New Submission Classes**: Introduced `MLDsaX509RequestSubmission.cs`
   - **Pipeline Updates**: Modified GenerateCertRequestsCommand.cs
   ```

4. **Test coverage:** Explain testing approach:
   ```markdown
   - Added unit tests for new certificate generation logic
   - Verified integration tests pass with new certificates
   - Tested on local development environment and SAW
   ```

5. **Breaking changes:** Call out any breaking changes explicitly

6. **Dependencies:** Mention any dependency updates or external package changes

### Review Process

1. **Self-review:** Review your own PR before requesting reviews
2. **Automated checks:** Ensure all CI/CD checks pass
3. **Request reviews:** Get sign-off from at least **2 FTEs**, including at least one other developer
4. **Address feedback:** Respond to all review comments
5. **Merge:** Once approved and checks pass, merge to `main`

### Merge Strategy

- Delete feature branch after successful merge

---

## Project Structure

```
ES.Build.Signing.Signer/
├── TarValon/                           # Signer executable (main tool)
├── ES.Build.Signing.Library/           # Core signing logic
├── ES.Build.Certificates/              # Certificate request and management
├── ES.Build.Certificates.Configuration/# ESRP certificate configuration
├── ES.Build.Signing.Cose/             # COSE signing implementation
├── ES.Build.Signing.Utilities/        # Shared utilities
├── ES.Build.Signing.Extensions/       # Extension methods
├── BootstrapCerts/                    # Certificate installation verification
├── SignCertInstaller/                 # Azure Key Vault certificate installer
├── SignToolInterceptor/               # SignTool wrapper
├── LegacySigner/                      # Legacy signing implementations
├── CatalogHelper/                     # Catalog file support
├── Pipelines/                         # Azure DevOps pipeline definitions
├── Scripts/                           # PowerShell utility scripts
├── Docs/                              # Comprehensive documentation (Obsidian vault)
├── TestExtensions/                    # Shared test utilities
└── *Tests/                            # Test projects (one per main project)
```

### Key Files

- `ES.Build.Signing.sln` - Main solution file
- `Directory.Build.props` - Shared build properties
- `Directory.Packages.props` - Central package version management
- `global.json` - .NET SDK version specification
- `Nuget.config` - NuGet feed configuration

---

## Additional Resources

### Documentation

- **Obsidian Vault:** `Docs\ES.Build.Signing\` (download [Obsidian](https://obsidian.md/download))
  - Concepts: Authenticode, Strong Name, Build Configuration
  - Tools: Detailed tool documentation
  - Troubleshooting: Common issues and resolutions
  - Telemetry: Monitoring and diagnostics

### Internal Resources

- **OSG Wiki:** [Build Tools Coding Standards](https://osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices)
- **Code Review:** [Code Review Best Practices](https://osgwiki.com/wiki/CodEx_Code_Review_Best_Practices)
- **Work Items:** [OS Repo Query](https://dev.azure.com/microsoft/OS/_queries/query/1892499e-c8e6-46f1-84e2-cac13d2c000e/)
- **Timebuild Configuration:** [OSGWiki Timebuild Configuration Sources](https://www.osgwiki.com/wiki/Timebuild_Configuration_Sources)

### Telemetry Dashboards

- **Signer Logs:** [Azure Log Analytics - Signing-Main](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/Microsoft.OperationalInsights/workspaces/Signing-Main/logs)
- **SignCertInstaller Logs:** [AppInsights](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/signcertinstaller/logs)
- **BootStrapCerts Logs:** [AppInsights](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/bootstrapcerts/logs)
- **Power BI Dashboard:** [Razzle Data Insights](https://msit.powerbi.com/groups/me/apps/b3f1c122-5a3c-4d49-81bb-9cbefad265af/reports/56f2fc1c-e1a9-408c-8042-1dbe94cddb5c/ReportSection8fb6d9000e4b57b9d61e)

### Contact

For questions or support, contact: **ft_signing@microsoft.com**

---

## Inner Source Model

This project follows the [Inner Source model](https://oe-documentation.azurewebsites.net/inner-source/index.html). Contributions from across Microsoft are welcome!

## License

For Microsoft internal use only.

---

**Thank you for contributing to ES.Build.Signing.Signer! 🎉**
