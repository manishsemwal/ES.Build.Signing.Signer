# Test Certificate Management - Threat Model

> **Note:** This document contains Mermaid diagrams. To view and edit these diagrams in VS Code, install the [Mermaid Chart extension](https://marketplace.visualstudio.com/items?itemName=mermaidchart.vscode-mermaid-chart) (Extension ID: `mermaidchart.vscode-mermaid-chart`).

## Overview

This threat model documents the security boundaries, trust zones, and potential threats in the ES Build Signing test certificate management and deployment process. The system manages the lifecycle of **Windows Test Certificates** from generation through deployment to various Key Vaults across different tenants and environments.

There are two separate instances of this service:
- **MSFT Tenant Instance (PPE/Non-prod)**: Generates Windows Test Certificates for IC vaults in the MSFT tenant with its own staging vaults
- **PME Tenant Instance (Production)**: Generates Windows Test Certificates for production vaults in the PME tenant with its own staging vaults

**Important**: All certificates generated are Windows Test Certificates. Certificates are NOT shared between the two instances - each instance maintains complete separation.

## Architecture Diagram

### Certificate Management Data Flow

![Certificate Requester Data Flow](../ES.Build.Signing/Diagrams/CertificateRequesterDataFlow.png)

> **Note**: The Mermaid source diagram is available at [TestCertificateManagement-DataFlow.md](../ES.Build.Signing/Diagrams/TestCertificateManagement-DataFlow.md) for editing and regeneration.

### Legend

- **<span style="color:#0b5394">Blue boxes</span>**: OneBranch Release Pipeline operations
- **<span style="color:#38761d">Green boxes</span>**: CALM / MSPKI Service components
- **<span style="color:#bf9000">Yellow boxes</span>**: Approval gates requiring Authorized Release Submitter
- **<span style="color:#783f04">Orange boxes</span>**: ESRP/PKITA authentication certificates
- **<span style="color:#351c75">Purple boxes</span>**: MSFT Tenant (PPE/Non-prod) Key Vaults
- **<span style="color:#990000">Red boxes</span>**: PME Tenant (Production) Key Vaults

**Managed Identities:**
- **CALM UAMI** in arrow labels: User-Assigned Managed Identity - authenticates exclusively to CALM/MSPKI
- **Key Vault UAMI** in arrow labels: User-Assigned Managed Identity - performs all Azure Key Vault operations

### Key Flow Steps

1. **Approval Gate 1**: Authorized Release Submitter approves pipeline trigger
2. **Generate Requests**: Certificate Requester creates certificate requests
3. **Upload Self-Signed**: Private keys preserved in staging vaults (via Key Vault UAMI)
4. **Get ESRP/PKITA Cert**: Retrieve authentication certificate from Key Vault (via Key Vault UAMI)
5. **CALM Authentication**: CALM UAMI uses ESRP/PKITA cert to authenticate to CALM / MSPKI
6. **Certificate Issuance**: Offline CA signs certificates through CALM service
7. **Approval Gate 2**: Authorized Release Submitter approves downloading signed certificates
8. **Get Signed Certificates**: Download CALM-issued public certificates from CALM / MSPKI
9. **Upload to Staging & Merge**: Staging AKV combines CALM-issued public certs with self-signed private keys (via Key Vault UAMI)
10. **Approval Gate 3**: Authorized Release Submitter approves deployment
11. **Deploy to Production**: Certificates deployed to IC vaults (MSFT) or Production vaults (PME) (via Key Vault UAMI)

### Key Vault Deployment Matrix

#### PME Tenant (Production Instance)

| Certificate Type | PME STAGKV | PME PRODKV | ESRP/PKITA Auth KV |
|-----------------|------------|------------|--------------------|
| Self-Signed Private Keys (initial generation, holds private key) | ✅ Yes | ❌ No | ❌ No |
| Windows Test Certs (CALM / MSPKI Issued, merged with self-signed private keys) | ✅ Yes (validation) | ✅ Yes | ❌ No |
| ESRP/PKITA Request Sign (for CALM / MSPKI auth) | ❌ No | ❌ No | ✅ Yes (dedicated) |

#### MSFT Tenant (PPE/Non-prod Instance)

| Certificate Type | MSFT STAGKV | MSFT ICKV | ESRP/PKITA Auth KV |
|-----------------|-------------|-----------|--------------------|
| Self-Signed Private Keys (initial generation, holds private key) | ✅ Yes | ❌ No | ❌ No |
| Windows Test Certs (CALM / MSPKI Issued, merged with self-signed private keys) | ✅ Yes (validation) | ✅ Yes | ❌ No |
| ESRP/PKITA Request Sign (for CALM / MSPKI auth) | ❌ No | ❌ No | ✅ Yes (dedicated) |

**Note**: Windows Test Certificates are NOT shared between PME and MSFT tenant instances. Each instance generates its own certificates independently.

## Security Boundaries

### 1. Trust Boundaries

| Boundary | Purpose | Trust Level |
|----------|---------|-------------|
| **OneBranch: Release Build Agent** | Secure storage and retrieval of signed public certificates | High Trust - Microsoft-managed |
| **CALM UAMI** | Authenticates exclusively to CALM / MSPKI using ESRP/PKITA certificate | High Trust - CALM authentication only |
| **Key Vault UAMI** | Performs all Azure Key Vault operations (read/write certificates) | High Trust - Key Vault operations only |
| **CALM / MSPKI** | Certificate Authority Lifecycle Management and Microsoft PKI service for certificate issuance and management | Highest Trust - Air-gapped offline CA |
| **ESRP/PKITA Auth Key Vault** | Stores ESRP/PKITA Request Sign certificate used by CALM UAMI to authenticate to CALM service | High Trust - Authentication credential store |
| **MSFT Tenant (PPE/Non-prod)** | Azure tenant for PPE/Non-prod IC vaults and staging | Medium Trust - Development/testing |
| **PME Tenant (Production)** | Azure tenant for production vaults and staging | High Trust - Production environment |

**Security Implications:**
- Each boundary represents a distinct trust zone with its own access controls
- Cross-boundary operations require explicit authorization
- **CALM UAMI** has a single, limited scope: authenticate to CALM / MSPKI using ESRP/PKITA certificate (no Key Vault access)
- **Key Vault UAMI** has exclusive responsibility for all Key Vault operations across all environments (no CALM access)
- Separation of managed identities provides defense-in-depth: compromise of one identity does not grant access to the other's resources
- CALM / MSPKI provides air-gapped security for offline CA operations and certificate management
- OneBranch boundary provides secure in-memory private-key operations
- Separate Azure tenants (MSFT for PPE/Non-prod, PME for Production) provide strong isolation
- ESRP/PKITA Request Sign certificate is used exclusively by CALM UAMI for authenticating to CALM / MSPKI

### 2. Key Vault Boundaries

| Key Vault Type | Environment | Azure Tenant | Purpose | Security Posture |
|---------------|-------------|--------------|---------|------------------|
| **STAGINGxKV (PME)** | Production Staging | PME Tenant | Staging for PME production certificates | Production staging, strict RBAC |
| **STAGINGxKV (MSFT)** | PPE/Non-prod Staging | MSFT Tenant | Staging for MSFT PPE/Non-prod certificates | Test staging, restricted access |
| **PRODxKVs** | Production | PME Tenant | Production signing certificates | Production certificates, strict RBAC |
| **ICxKVs** | PPE/Non-prod | MSFT Tenant | Partner and internal testing certificates | Test certificates, controlled access |

**Security Implications:**
- Separate Key Vaults for different environments prevent cross-contamination
- **Strong tenant isolation**: MSFT tenant (PPE/Non-prod) and PME tenant (Production) are completely separate
- Each tenant instance has its own staging vaults for validation before production deployment
- Diagnostic logging to Log Analytics for audit trail
- Network Security Perimeter (NSP) protection (currently in Learning mode)

### 3. Process Boundaries

The certificate lifecycle includes multiple stages with distinct security contexts:

1. **Generation Phase**: Certificate request generation by Certificate Requester
2. **Submission Phase**: MSPKI request submission through Authorized Submitter
3. **Issuance Phase**: Offline CA processing in CALM environment
4. **Deployment Phase**: Upload to appropriate Key Vaults

## Threat Analysis

### T1: Unauthorized Certificate Request Generation

**Threat**: Attacker generates malicious certificate requests to obtain certificates for code signing attacks.

**Mitigations:**
- ✅ **Authorized Tooling**: Certificate Requester tool controlled and versioned
- ✅ **Source Control**: Certificate request configurations in Git with audit history
- ✅ **Managed Identity Separation**: CALM UAMI exclusively handles CALM authentication; Key Vault UAMI exclusively handles Key Vault access
- ✅ **Certificate-Based Authentication**: CALM UAMI uses ESRP/PKITA Request Sign certificate to authenticate to CALM
- ⚠️ **Key Vault Access Control**: ESRP/PKITA certificate access restricted to Key Vault UAMI via RBAC (some vaults still on Access Policies)
- ⚠️ **Request Validation**: Limited validation of certificate parameters at generation

**Residual Risk**: MEDIUM - Request generation not strongly gated

**Recommendation**: Implement policy-based validation of certificate requests (key algorithms, key sizes, subject names, EKUs)

---

### T2: MSPKI Submission Bypass

**Threat**: Attacker bypasses Authorized Submitter to submit malicious certificate requests directly to Offline CA.

**Mitigations:**
- ✅ **Certificate-Based Authentication**: Access to CALM / MSPKI requires ESRP/PKITA Request Sign certificate via CALM UAMI
- ✅ **Identity Separation**: CALM UAMI is dedicated solely to CALM/MSPKI authentication and has no Key Vault permissions
- ✅ **Authorized Submitter Gating**: Only Authorized Submitter can interact with Offline CA
- ✅ **CALM Air-Gap**: Offline CA is air-gapped, not directly accessible
- ✅ **CALM / MSPKI Service Authentication**: Service enforces authentication
- ✅ **Request Approval Workflow**: Human approval required in MSPKI process

**Residual Risk**: LOW - Strong separation between requester and CA

---

### T3: Certificate Signing Attack via Compromised CA

**Threat**: Attacker compromises Offline CA to issue unauthorized certificates.

**Mitigations:**
- ✅ **Air-Gapped CA**: Offline CA in CALM / MSPKI is physically/logically isolated
- ✅ **HSM Protection**: Private keys stored in Hardware Security Modules
- ✅ **Limited Access**: Minimal personnel with CA access
- ✅ **Audit Logging**: All CA operations logged
- ✅ **Certificate Transparency**: Public certificates subject to CT logging
- ✅ **Service-Based Access**: CALM / MSPKI service provides controlled interface to CA

**Residual Risk**: VERY LOW - Air-gap and HSM protection

---

### T4: Man-in-the-Middle on Certificate Distribution

**Threat**: Attacker intercepts signed certificates during distribution from OneBranch to Key Vaults.

**Mitigations:**
- ✅ **TLS Encryption**: All communications over HTTPS/TLS
- ✅ **OneBranch Authentication**: Microsoft Entra ID authentication required
- ✅ **Certificate Validation**: Public certificate signatures validated on download

**Residual Risk**: LOW - TLS provides adequate protection

---

### T5: Unauthorized Key Vault Upload

**Threat**: Attacker uploads malicious or revoked certificates to Key Vaults.

**Mitigations:**
- ✅ **Dedicated Identity**: Key Vault UAMI exclusively handles all Key Vault operations
- ✅ **Separate Environments**: Staging, Production, and IC Key Vaults isolated
- ✅ **Audit Logging**: All Key Vault operations logged to Log Analytics
- ⚠️ **RBAC Authorization**: Key Vault access for Key Vault UAMI controlled via Access Policies (Many not using Azure RBAC)
- ⚠️ **No Certificate Validation on Upload**: Key Vault accepts any valid certificate format

**Residual Risk**: MEDIUM - Relies on Access Policies for authorization

**Recommendation**: Implement pre-upload validation to verify certificate chain and revocation status

---

### T6: Cross-Environment Certificate Leakage

**Threat**: Production certificates inadvertently deployed to staging or test environments, or cross-tenant leakage between MSFT and PME tenants.

**Note**: While the PME tenant is used for production workflows, all certificates generated by this system are Windows Test Certificates, not production signing certificates. The risk is about deployment to incorrect environments within or across tenant instances.

**Mitigations:**
- ✅ **Tenant Isolation**: MSFT tenant (PPE/Non-prod) and PME tenant (Production) are completely separate
- ✅ **Separate Service Instances**: Two independent instances of the service, one per tenant
- ✅ **Separate Key Vaults**: Physical separation of staging/prod Key Vaults within each tenant
- ✅ **Pipeline Validation**: Deployment pipelines validate target environment
- ⚠️ **Manual Upload Paths**: Step 8-11 manual uploads could target wrong vault within a tenant

**Residual Risk**: LOW - Strong tenant isolation reduces risk; MEDIUM within single tenant

**Recommendation**: Automate all certificate deployments through pipeline with environment validation

---

### T7: Incomplete Certificate Merge

**Threat**: Failure in the certificate merge process results in either:
- Self-signed certificates (without CALM / MSPKI chain) being deployed to production
- CALM / MSPKI public certificates deployed without corresponding private keys

**Mitigations:**
- ✅ **Staging Validation**: Merge process occurs in staging vaults before production deployment
- ✅ **Key Vault Merge Operation**: Azure Key Vault handles the merge operation securely
- ⚠️ **Limited Validation**: No automated verification that merged certificate has both valid private key and CALM / MSPKI chain
- ⚠️ **Manual Process Steps**: Steps 8-11 are manual and could be performed out of order

**Residual Risk**: MEDIUM - Process error could result in unusable or insecure certificates

**Recommendation**: 
- Implement automated validation after merge to verify certificate has both private key and valid CALM / MSPKI chain
- Automate the upload and merge process to eliminate manual ordering errors
- Add pre-deployment validation to reject certificates without proper CALM / MSPKI chain

---

### T8: Self-Signed Certificate Abuse

**Threat**: Self-signed private keys used without being merged with CALM / MSPKI issued certificates, or used directly in production.

**Context**: Self-signed certificates are generated first to create and preserve the private key in staging vaults. Once CALM / MSPKI issues the corresponding public certificate, it is merged with the self-signed private key to create the complete certificate.

**Mitigations:**
- ✅ **Staging-Only Storage**: Self-signed private keys only uploaded to staging vaults and are disabled until CA-signed (step 8)
- ✅ **Tenant Separation**: MSFT tenant staging vaults separate from PME production vaults
- ✅ **Merge Process**: Production systems only receive merged certificates (CALM / MSPKI public cert + self-signed private key)
- ✅ **Certificate Validation**: Production systems validate certificate chains
- ⚠️ **Policy Enforcement**: No automated policy preventing unmergerd self-signed certs in prod

**Residual Risk**: LOW for cross-tenant; MEDIUM within PME tenant - Process-based control

---

### T9: ESRP/PKITA Authentication Certificate Compromise

**Threat**: Attacker compromises the ESRP/PKITA Request Sign certificate to impersonate CertificateRequester and submit unauthorized certificate requests to CALM / MSPKI.

**Mitigations:**
- ✅ **Key Vault Storage**: Certificate stored in dedicated Key Vault with strict RBAC
- ✅ **Non-Exportable Keys**: Private key marked as non-exportable
- ✅ **HSM-Backed**: Key stored in managed HSM for production
- ✅ **Identity Separation**: Only Key Vault UAMI can read the certificate from Key Vault; only CALM UAMI can use it for CALM authentication
- ✅ **Limited Scope**: CALM UAMI has no Key Vault permissions; Key Vault UAMI has no CALM access
- ✅ **Audit Logging**: All Key Vault access operations logged
- ✅ **Certificate Rotation**: Regular rotation of authentication certificates

---

### T10: ESRP/PKITA Certificate Distribution Attack

**Threat**: Attacker attempts to copy ESRP/PKITA Request Sign certificate to other Key Vaults for broader access.

**Mitigations:**
- ✅ **Dedicated Key Vault**: Certificate lives in its own Key Vault, not distributed
- ✅ **RBAC Restrictions**: Only Key Vault UAMI has Get Secret/Certificate permissions to retrieve the cert
- ✅ **Identity Isolation**: CALM UAMI (CALM auth) cannot access Key Vaults; Key Vault UAMI (KV operations) cannot access CALM
- ✅ **No Distribution Logic**: System design does not include distribution of this certificate
- ✅ **Audit Trail**: All access attempts logged

**Residual Risk**: VERY LOW - Technical controls prevent distribution

**Recommendation**: Implement alerting on any unexpected access patterns to ESRP/PKITA Auth Key Vault

---

### T11: Unauthorized Certificate Download

**Threat**: Attacker downloads CA-issued test certificates from storage (step 10).

**Mitigations:**
- ✅ **Access Controls**: Requires CALM client-level access gated by authentication
- ⚠️ **Public Certificate Files**: Public certificates don't contain private keys
- ⚠️ **Audit Logging**: Download operations may not be comprehensively logged

**Residual Risk**: LOW - Public certificates have limited attack value

**Recommendation**: Implement comprehensive audit logging for all certificate file access

---

### T12: Cross-Tenant Instance Confusion

**Threat**: Certificates generated by one service instance (MSFT tenant for PPE/Non-prod) are incorrectly deployed to the other instance's vaults (PME tenant for Production) or vice versa.

**Mitigations:**
- ✅ **Separate Service Instances**: Two completely independent service instances
- ✅ **Tenant Isolation**: Azure tenant boundaries prevent cross-tenant access
- ✅ **Separate Staging Vaults**: Each instance has its own staging vaults in its respective tenant
- ✅ **Authorization Separation**: Service principals scoped to their respective tenants
- ✅ **Configuration Isolation**: Separate configuration files per instance
- ⚠️ **Human Error**: Manual operations could target wrong tenant if not careful

**Residual Risk**: VERY LOW - Strong platform-level tenant isolation

**Recommendation**: Add tenant validation checks in deployment automation

---

### T13: Supply Chain Attack via Certificate Tooling

**Threat**: Malicious code injected into Certificate Requester or related tools.

**Mitigations:**
- ✅ **Source Control**: All tools in version-controlled repository
- ✅ **Code Review**: Pull request review required
- ✅ **Pipeline Build**: Tools built in controlled CI/CD pipeline

---

### T14: Managed Identity Compromise

**Threat**: Attacker compromises one or both managed identities to gain unauthorized access to CALM/MSPKI or Key Vaults.

**Mitigations:**
- ✅ **Separation of Duties**: CALM UAMI (CALM auth) and Key Vault UAMI (KV ops) have non-overlapping permissions
- ✅ **Limited Scope**: CALM UAMI cannot access Key Vaults; Key Vault UAMI cannot access CALM/MSPKI
- ✅ **OneBranch Isolation**: Managed identities only accessible within OneBranch pipeline context
- ✅ **Audit Logging**: All managed identity operations logged
- ✅ **No Persistent Credentials**: Managed identities use Azure AD tokens with limited lifetime
- ⚠️ **Defense in Depth**: Compromise of Key Vault UAMI grants access to all Key Vaults across environments

**Residual Risk**: MEDIUM - Key Vault UAMI has broad Key Vault access across environments

**Recommendation**: 
- Consider further segmenting Key Vault UAMI permissions by environment (separate UAMIs for staging vs production)
- Implement conditional access policies for managed identity usage
- Enable Key Vault firewall rules to restrict access to OneBranch IP ranges only

---

## Security Recommendations

### Immediate Actions

1. **Automate Certificate Deployment** (Priority: HIGH)
   - Eliminate manual upload steps (8-11) with automated pipeline
   - Add environment validation before deployment
   - Implement approval gates for production deployments

2. **Enable NSP Enforcement Mode** (Priority: HIGH)
   - Transition from Learning to Enforced for Key Vault NSPs
   - Start with staging environments, validate, then production
   - Document allowed traffic patterns

### Short-Term Improvements

3. **Certificate Upload Validation** (Priority: MEDIUM)
   - Implement pre-upload validation for certificate chain
   - Check certificate revocation status before upload
   - Validate certificate metadata matches target environment

4. **Enhanced Audit Logging** (Priority: MEDIUM)
   - Comprehensive logging of certificate file access
   - Correlation of certificate lifecycle events
   - Alert on anomalous certificate operations

### Long-Term Improvements

5. **Private Endpoint Migration** (Priority: MEDIUM)
   - Migrate Key Vault access to private endpoints
   - Eliminate public internet exposure
   - Align with zero-trust network architecture

6. **Certificate Lifecycle Automation** (Priority: LOW)
   - Automated certificate rotation and renewal
   - Certificate expiration monitoring and alerting
   - Integration with certificate inventory system

## Process Documentation

### Certificate Request Flow

1. **Generate test certificate requests** - Certificate Requester tool creates CSRs with approved parameters
2. **Upload self-signed Private Certs** - Key Vault UAMI deploys self-signed certificates (with private keys) to respective tenant's staging vaults to preserve private keys for later merging
3. **Get ESRP Request Sign Cert** - Key Vault UAMI retrieves ESRP/PKITA Request Sign certificate from dedicated Key Vault
4. **Submit MSPKI Request** - CALM UAMI uses ESRP/PKITA certificate to authenticate and submit CSR to CALM / MSPKI service (requires approval)
5. **MSPKI Processing** - Request routed through Authorized Submitter to Offline CA in CALM / MSPKI
6. **CALM / MSPKI Issuance** - Offline CA signs certificate and returns via CALM / MSPKI service
7. **Get Signed Public Certificates** - Retrieve signed certificates from CALM
8. **Upload Windows Test Certificates** - Key Vault UAMI deploys CALM / MSPKI-issued Windows Test Certificates to staging vaults where they are merged with the private keys from the self-signed certificates
9. **Download CA Issued test certificates** - Retrieve certificates for verification
10. **Migrate / Deploy Certificates** - Key Vault UAMI performs final deployment to production Key Vaults in PME tenant or IC vaults in MSFT tenant

## Compliance Considerations

- **Key Storage**: All private keys stored in Azure Key Vault with HSM backing for production
- **Audit Retention**: Log Analytics workspace retains logs per compliance requirements
- **Access Reviews**: Regular review of RBAC assignments and security group memberships
- **Certificate Validity**: Test certificates have limited validity periods
- **Revocation**: Certificate revocation process documented and tested
- **Incident Response**: Certificate compromise procedures documented

## Conclusion

The Test Certificate Management process implements defense-in-depth security through:
- Strong separation between certificate requesters and issuers
- Air-gapped Offline CA for certificate signing
- Multiple trust boundaries with distinct access controls
- Environment isolation (staging, production, internal/partner)
- **Complete tenant instance separation**: PME and MSFT instances do not share certificates
- Comprehensive audit logging across all stages

**Important Context**: This system generates Windows Test Certificates for both instances. While the PME tenant instance supports production workflows, all certificates are still categorized as test certificates. The two instances (PME and MSFT) operate independently and do not share certificates.

The primary risk areas are:
1. **Manual processes** (steps 8-11) prone to human error - should be automated
2. **NSP Learning mode** - should transition to enforcement
3. **Limited certificate validation** at request and upload stages

Implementing the recommended mitigations will significantly reduce the attack surface and improve the security posture of the certificate management lifecycle.
