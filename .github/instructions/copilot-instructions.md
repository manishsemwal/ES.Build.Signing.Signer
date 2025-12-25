# GitHub Copilot Instructions for ES.Build.Signing.Signer

## Project Overview

This repository contains the ES Windows Build signing tools used for code signing operations in the Windows build environment. The tools handle Authenticode signing, Strong Name signing, certificate management, and ESRP (Enterprise Signing and Release Platform) integration.

## Architecture & Key Components

### Core Tools

1. **Signer (TarValon)** - Primary signing orchestration tool
   - Prepares inputs for ESRPClient
   - Manages ESRPClient invocations and error handling
   - Handles Authenticode and Strong Name signing
   - Generates SignInfoFiles in `%_NTTREE%\signinfo` for build transparency
   - Provides extensive telemetry via ETW and AppInsights

2. **BootstrapCerts (Aridhol)** - Certificate verification and installation
   - Verifies all required certificates are installed for Authenticode signing
   - Installs missing certificates as needed
   - Works with build configuration files

3. **SignCertInstaller (Malkier)** - Azure Key Vault certificate installer
   - Downloads certificates from Azure Key Vault
   - Installs certificates into local machine certificate store
   - Uses Windows API `CertAddCertificateContextToStore`

4. **ESRPClient** - External dependency for ESRP service interaction
   - Manages submission of signing requests to PRSS/ESRP services
   - Not part of this repository

5. **SignTool** - External Microsoft tool
   - Used for applying detached signatures
   - Verifies signed files

### Major Projects & Directories

- **TarValon/** - Signer executable (main entry point)
- **ES.Build.Signing.Library/** - Core signing logic and orchestration
- **ES.Build.Certificates/** - Certificate request and management functionality
- **ES.Build.Certificates.Configuration/** - Certificate configuration handling (ESRP)
- **ES.Build.Signing.Cose/** - COSE (CBOR Object Signing and Encryption) signing
- **ES.Build.Signing.Utilities/** - Shared utilities (logging, file operations, process helpers)
- **ES.Build.Signing.Extensions/** - Extension methods
- **SignCertInstaller/** - Certificate installer tool
- **BootstrapCerts/** - Certificate bootstrapping tool
- **LegacySigner/** - Legacy signing implementations
- **CatalogHelper/** - Catalog file signing support
- **SignToolInterceptor/** - SignTool wrapper/interceptor
- **Pipelines/** - Azure DevOps pipeline definitions
- **Docs/** - Comprehensive documentation (Obsidian vault format)

## Technology Stack

- **.NET 10.0** (net10.0) - Primary target framework for most projects
- **.NET 8.0** (net8.0) - Used by KeyVaultObserver components
- **netstandard2.0** - SigningContractsCommon for broader compatibility
- **C# with nullable reference types enabled**
- **Implicit usings enabled** across all projects
- **Central Package Management** via `Directory.Packages.props`

### Key Dependencies

- **Microsoft.EsrpClient** (v1.2.162) - ESRP client library
- **Azure.Security.KeyVault.Certificates** & **Azure.Security.KeyVault.Secrets** - Azure Key Vault integration
- **Azure.Identity** - Azure authentication
- **CoseHandler**, **CoseSign1**, **CoseIndirectSignature** - COSE signing
- **Microsoft.CoseSign1.Esrp** - ESRP COSE signing
- **TDK** (Test Data Kit) libraries - Telemetry and diagnostics
- **Polly** - Resilience and retry policies
- **Newtonsoft.Json** - JSON serialization

## Coding Standards & Patterns

### General Principles

1. **Sealed by Default** - Make classes `sealed` unless designed for inheritance
2. **Nullable Reference Types** - All projects have `<Nullable>enable</Nullable>`
3. **Implicit Usings** - Common namespaces are implicitly imported
4. **Invariant Globalization** - All projects use `<InvariantGlobalization>true</InvariantGlobalization>`
5. **x64 Only** - Platform target is x64 across all projects

### Naming Conventions

- Use descriptive, meaningful names for classes, methods, and variables
- Internal code names: TarValon (Signer), Aridhol (BootstrapCerts), Malkier (SignCertInstaller)
- Interface naming: Prefix with `I` (e.g., `ICoseSigner`, `ISigningTelemetry`, `IProcessHelper`)
- Test classes: Suffix with `Tests` (e.g., `CertificateRequestHelperTests`)

### File Operations

- Use `LongPath` and `LongFile` APIs for all file operations
- Implement retry logic around all file access operations
- All file paths should be absolute paths
- Use `RetryFileHelper` for resilient file operations

### Error Handling

- Strongly typed exceptions with specific error codes (see `SignerException`, `CoseSignerException`)
- Emit telemetry on ALL errors by default
- Unique error messages and error codes for diagnosability
- Route ESRP service failures to owning teams with diagnostic information

### Telemetry & Logging

- Use ETW (Event Tracing for Windows) and AppInsights
- Provider Name: `Microsoft.Internal.Windows.Build.Signing.*`
- Implement comprehensive telemetry in all signing operations
- Use TDK libraries for structured telemetry

### Testing

- MSTest framework for unit and integration tests
- Test classes use `[TestClass]` attribute
- Use `[PipelineTestClass]` for tests that run in CI pipelines
- Extensive mocking with interfaces for testability
- Test data stored in TestData directories

## Domain-Specific Knowledge

### Signing Types

**Authenticode Signing**
- Digital signatures for PE files (EXE, DLL, SYS, etc.)
- Uses certificates from trusted CAs
- Process: hash file → sign hash with private key → embed signature in file header
- Verifiable by OS to ensure authenticity and integrity

**Strong Name Signing**
- For .NET managed assemblies
- Requires Windows public key (PRSS will reject without it)
- Ensures assembly authenticity and prevents tampering
- Uses key pairs (private for signing, public for verification)
- Public key token derived from hashing the full public key

**COSE Signing**
- CBOR Object Signing and Encryption standard
- Supported signers: `EsrpGatewayCoseSigner`, `X509CertificateCoseSigner`
- Used for modern signing scenarios

### Certificate Management

**Certificate Types**
- RSA certificates (default key length: 2048 bits)
- ECC certificates (default key length: 521 bits)
- MLDsa certificates (quantum-resistant)

**Certificate Sources**
- Azure Key Vault (primary source)
- Local certificate stores
- Certificate requests submitted to CA via ESRP

**Key OIDs**
- EKU (Enhanced Key Usage): `2.5.29.37`
- Enrollment Crypto Provider: `1.3.6.1.4.1.311.13.2.2`
- Template Name: `1.3.6.1.4.1.311.20.2`
- RSA: `1.2.840.113549.1.1.1`
- ECC: `1.2.840.10045.2.1`

### Build Configuration

- Hierarchical override model starting from buildsvc page down to source files
- Build configuration files define signing scenarios and certificate mappings
- Files: `build-default.config`, `timebuild-merged.config`, `build-exe-merged.config`
- Environment variables: `%BUILD_CONFIG_FILE%`, `%_NTTREE%`, `%OBJECT_ROOT%`, `%_BuildAlt%`

### ESRP Integration

- ESRP (Enterprise Signing and Release Platform) is Microsoft's internal signing service
- Gateway client for modern integration: `Microsoft.ESRP.Gateway.Client`
- Configuration handled by `ES.Build.Certificates.Configuration`
- Retry logic and resilience patterns for service calls

## Common Development Tasks

### Adding New Signing Scenarios

1. Define scenario in build configuration
2. Update `ScenarioProvider` and `ScenarioHandleFactory`
3. Implement signing logic in appropriate tool wrapper
4. Add telemetry events
5. Create comprehensive tests

### Working with Certificates

1. Use `CertificateRequestHelper` for generating certificate requests
2. Use `KeyVaultCertificateHelper` for Azure Key Vault operations
3. Use `CertificateFileAndStoreWrapper` for certificate store operations
4. Always handle certificate expiration checking

### Adding Telemetry

1. Define EventData classes for structured logging
2. Use `ISigningTelemetry` interface
3. Emit events for operations, errors, and performance metrics
4. Include enough context for troubleshooting

### Process Execution

1. Use `IProcessHelper` for all external process invocations
2. Implement retry logic around process calls
3. Set appropriate timeouts
4. Capture stdout, stderr, and exit codes
5. Log all process invocations with telemetry

## Response Files & Command Line

- Tools support response files with `@responseFile` syntax
- Environment variables should come through response files, not direct access
- Build configuration passed via response files from MSBuild
- Avoid hard-coded paths; accept paths via command line arguments

## Pipeline & CI/CD

- OneBranch pipelines for CI/CD
- Regression test suite runs in CI pipeline
- Gates signing tool updates before deployment
- Telemetry dashboards in Azure Portal and Power BI

### Telemetry Resources

- **Signer logs**: Azure Log Analytics workspace "Signing-Main"
- **SignCertInstaller logs**: AppInsights "signcertinstaller"
- **BootStrapCerts logs**: AppInsights "bootstrapcerts"
- **Rings logs**: Log Analytics workspace "Rings"
- **Dashboard**: [Razzle Data Insights Power BI](https://msit.powerbi.com/groups/me/apps/b3f1c122-5a3c-4d49-81bb-9cbefad265af/reports/56f2fc1c-e1a9-408c-8042-1dbe94cddb5c/ReportSection8fb6d9000e4b57b9d61e)

## Security Considerations

- Never log sensitive data (private keys, passwords, secrets)
- Use secure credential handling via Azure Key Vault
- Implement proper certificate validation
- Follow principle of least privilege for certificate access
- Admin mode required for certificate installation

## Performance Considerations

- Multi-thread service client calls where possible
- Break large signing operations into smaller time-based units
- Consider memory-mapped files for repeated file access
- Native compilation for improved startup speed (future consideration)
- Use efficient file hashing algorithms (SHA256, SHA384)

## Code Quality TODO Items

From the TODO.txt file, when contributing keep these in mind:
- Retry logic around all Process and file operations
- Consolidate logging and telemetry
- Remove dead code and unused dependencies
- Limit package references in executables
- Use global usings for common namespaces
- Create FileHelper abstraction for consistent file access
- Make classes sealed or private where possible
- Validate all public method parameters
- Separate logic classes from data classes
- Consider System.Text.Json migration from Newtonsoft.Json

## Documentation

- Comprehensive docs in `Docs/ES.Build.Signing/` (Obsidian vault)
- Use Obsidian to browse: https://obsidian.md/download
- Documentation sections:
  - Concepts/ - Fundamental signing concepts
  - Tools/ - Tool-specific documentation
  - Troubleshooting/ - Error resolution guides
  - Telemetry/ - Telemetry and monitoring
  - Diagrams/ - Architecture diagrams

## Contact & Support

- Team email: ft_signing@microsoft.com
- For signing errors, check Azure Portal logs and Power BI dashboards
- Regression test failures: Check pipeline logs and telemetry dashboards

## When Generating Code

1. **Follow the existing patterns** in similar files
2. **Use interfaces** for all major components to enable testing
3. **Add comprehensive error handling** with telemetry
4. **Include retry logic** for I/O and service calls
5. **Write tests** for all new functionality
6. **Use sealed classes** unless inheritance is required
7. **Validate parameters** at the start of public methods
8. **Use absolute file paths** and LongPath APIs
9. **Add XML documentation comments** to public APIs
10. **Consider telemetry and diagnostics** from the start

## Example Code Patterns

### Process Execution
```csharp
var result = await processHelper.ExecuteProcessAsync(
    executablePath,
    arguments,
    timeout,
    cancellationToken);
signingTelemetry.LogToolInvocation(toolName, result.ExitCode, result.Duration);
```

### Certificate Loading
```csharp
var cert = await KeyVaultCertificateHelper.GetCertificateAsync(
    keyVaultClient,
    vaultUri,
    certificateName,
    cancellationToken);
```

### File Operations with Retry
```csharp
await RetryFileHelper.RetryFileOperationAsync(
    async () => await File.WriteAllTextAsync(path, content),
    maxRetries: 3);
```

---

*This instructions file provides comprehensive context for GitHub Copilot to generate appropriate code suggestions, understand the codebase architecture, and follow established patterns and conventions.*
