# Key Vault NSP Ev2 Deployment - Threat Model

> **Note:** This document contains Mermaid diagrams. To view and edit these diagrams in VS Code, install the [Mermaid Chart extension](https://marketplace.visualstudio.com/items?itemName=mermaidchart.vscode-mermaid-chart) (Extension ID: `mermaidchart.vscode-mermaid-chart`).

## Overview

This threat model documents the security boundaries, trust zones, and potential threats in the ES Build Signing Key Vault deployment process using Express V2 (Ev2). The deployment manages Azure Key Vaults across multiple tenants, subscriptions, and rings with Network Security Perimeter (NSP) protection.

## Architecture Diagrams

### Deployment Orchestration Flow

::: mermaid
graph TD
    ADO[Azure DevOps Pipeline<br/>ES.Build.Signing.Ev2.yml]
    Artifacts[Service Artifacts<br/>Bicep Templates & Configs]
    Ev2Service[Ev2 Service<br/>ID: 34d1112d-5d33-4534-89fc-88a1bab58688]
    StageMap[Stage Map v0.0.5]
    RolloutSpec[Rollout Specifications]
    
    ReleaseSubmitters[Release Submitters<br/>Trigger Deployments]
    ReleaseApprovers[Release Approvers<br/>Manual Approval]
    
    MSFTDeploy[MSFT Tenant Deployment<br/>Dev/Test Environment]
    PMEDeploy[PME Tenant Deployment<br/>Production Environment]
    
    Ev2Portal[Ev2 Portal<br/>ra.ev2portal.azure.net]
    
    ADO -->|Packages| Artifacts
    Artifacts -->|Submit| Ev2Service
    ReleaseSubmitters -->|Initiates| Ev2Service
    Ev2Service --> StageMap
    Ev2Service --> RolloutSpec
    ReleaseApprovers -->|Approves<br/>Each Stage| Ev2Service
    Ev2Service -->|Deploy| MSFTDeploy
    Ev2Service -->|Deploy| PMEDeploy
    Ev2Service -->|Status| Ev2Portal
    
    style Ev2Service fill:#ff99cc,stroke:#990066,stroke-width:2px,color:#000
    style ReleaseApprovers fill:#ffb3b3,stroke:#cc0000,stroke-width:2px,color:#000
    style ReleaseSubmitters fill:#ffb3b3,stroke:#cc0000,stroke-width:2px,color:#000
    style MSFTDeploy fill:#99ccff,stroke:#0066cc,stroke-width:2px,color:#000
    style PMEDeploy fill:#ffcc99,stroke:#cc6600,stroke-width:2px,color:#000
:::

### MSFT Tenant Architecture (Dev/Test)

::: mermaid
graph TD
    MSFTTenant[MSFT Tenant<br/>Tenant ID: 72f988bf-86f1-41af-91ab-2d7cd011db47]
    MSFTSub[Subscription: Core-ES-Signing-Dev<br/>ID: 3f01c831-e426-4e17-99dd-de39d98c4ead]
    
    MSFTTenant --> MSFTSub
    
    subgraph Rings["MSFT Deployment Rings"]
        IngestMSFT[Ingest Ring]
        DevCanary[Dev Canary]
        DevPilot[Dev Pilot]
        DevHeavy[Dev Heavy]
        FastMSFT[Fast Ring]
    end
    
    MSFTSub --> IngestMSFT & DevCanary & DevPilot & DevHeavy & FastMSFT
    
    subgraph US["United States Regions"]
        subgraph WUS["West US"]
            NSPWUS[NSP: nsp-westus]
            KVWUS1[ic-test-stage]
        end
        
        subgraph WUS2["West US 2"]
            NSPWUS2[NSP: nsp-westus2]
            KVWUS2[es-ic-ingestion]
        end
        
        subgraph WUS3["West US 3"]
            NSPWUS3[NSP: nsp-westus3]
            KVWUS3_1[es-dev-staging]
            KVWUS3_2[es-dev-staging-auth]
            KVWUS3_3[es-partner-test-intel]
            KVWUS3_4[dev-scaas-us3]
            KVWUS3_5[observer-kv1]
        end
    end
    
    subgraph EU["Europe"]
        NSPWE[NSP: nsp-westeurope]
        KVWE1[fast-test-ingest]
        KVWE2[fast-test-we]
    end
    
    subgraph BR["Brazil"]
        NSPBR[NSP: nsp-brazilsouth]
        KVBR1[es-ic-kv4b]
        KVBR2[es-ic-kv4]
        KVBR3[tb-ic-kv4]
    end
    
    subgraph ZA["South Africa"]
        NSPZA[NSP: nsp-southafricanorth]
        KVZA1[es-ic-kv5b]
        KVZA2[es-ic-kv5]
        KVZA3[tb-ic-kv5]
    end
    
    subgraph KR["Korea"]
        NSPKR[NSP: nsp-koreacentral]
        KVKR1[es-ic-kv7b]
        KVKR2[es-ic-kv7]
        KVKR3[tb-ic-kv7]
    end
    
    subgraph AU["Australia"]
        NSPAU[NSP: nsp-australiacentral]
        KVAU1[es-ic-kv8b]
        KVAU2[es-ic-kv8]
        KVAU3[tb-ic-kv8]
    end
    
    IngestMSFT --> NSPWUS & NSPWUS2 & NSPWUS3 & NSPWE
    DevCanary --> NSPBR & NSPZA & NSPKR & NSPAU
    FastMSFT --> NSPWE
    
    NSPWUS -.-> KVWUS1
    NSPWUS2 -.-> KVWUS2
    NSPWUS3 -.-> KVWUS3_1 & KVWUS3_2 & KVWUS3_3 & KVWUS3_4 & KVWUS3_5
    NSPWE -.-> KVWE1 & KVWE2
    NSPBR -.-> KVBR1 & KVBR2 & KVBR3
    NSPZA -.-> KVZA1 & KVZA2 & KVZA3
    NSPKR -.-> KVKR1 & KVKR2 & KVKR3
    NSPAU -.-> KVAU1 & KVAU2 & KVAU3
    
    style MSFTTenant fill:#99ccff,stroke:#0066cc,stroke-width:3px,color:#000
    style MSFTSub fill:#b3d9ff,stroke:#0066cc,stroke-width:2px,color:#000
:::

### PME Tenant Architecture (Production)

::: mermaid
graph TD
    PMETenant[PME Tenant<br/>Tenant ID: 975f013f-7f24-47e8-a7d3-abc4752bf346]
    
    PMESub1[Subscription 1: Core-ES-Build-Signing-PME<br/>ID: bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c]
    PMESub2[Subscription 2: Core-ES-Build-Signing-Partners-PME<br/>ID: 72d58ce5-8aac-4a0f-95e4-773aaabddeae]
    
    PMETenant --> PMESub1
    PMETenant --> PMESub2
    
    Stage1[Stage 1: Dogfood - IngestPME]
    Stage2[Stage 2: Prime Ring 1]
    Stage3[Stage 3: Prime Ring 2]
    Stage4[Stage 4: Fast Ring 1]
    Stage5[Stage 5: Fast Ring 2]
    Stage6[Stage 6: IM Ring 1]
    Stage7[Stage 7: IM Ring 2]
    Stage8[Stage 8: RS Ring 1]
    Stage9[Stage 9: RS Ring 2]
    Stage10[Stage 10: SCaaS Ring 1]
    Stage11[Stage 11: SCaaS Ring 2]
    
    PMESub1 --> Stage1
    Stage1 -->|12h Wait| Stage2
    Stage2 -->|12h Wait| Stage3
    Stage3 -->|12h Wait| Stage4
    Stage4 -->|12h Wait| Stage5
    Stage5 -->|12h Wait| Stage6
    Stage6 -->|12h Wait| Stage7
    Stage7 -->|12h Wait| Stage8
    Stage8 -->|12h Wait| Stage9
    Stage9 -->|12h Wait| PMESub2
    
    PMESub2 --> Stage10
    Stage10 -->|12h Wait| Stage11
    
    NSPCUS1[NSP: nsp-centralus]
    NSPWUS1[NSP: nsp-westus]
    NSPWUS21[NSP: nsp-westus2]
    NSPWUS31[NSP: nsp-westus3]
    NSPEUS1[NSP: nsp-eastus]
    
    Stage1 --> NSPWUS1
    Stage1 --> NSPWUS31
    Stage2 --> NSPWUS1
    Stage2 --> NSPEUS1
    Stage3 --> NSPWUS1
    Stage4 --> NSPCUS1
    Stage4 --> NSPWUS21
    Stage4 --> NSPEUS1
    Stage5 --> NSPCUS1
    Stage6 --> NSPWUS1
    Stage7 --> NSPWUS1
    Stage8 --> NSPWUS1
    Stage8 --> NSPEUS1
    Stage9 --> NSPWUS1
    
    NSPCUS1 -.-> KVCUS1[pmees-fast-test-ingest]
    NSPCUS1 -.-> KVCUS2[pmees-prime-test-ingest]
    
    NSPWUS1 -.-> KVWUS1[pmees-test-stage]
    NSPWUS1 -.-> KVWUS2[pmees-test-ingest-sha384]
    NSPWUS1 -.-> KVWUS3[pmees-test-ingest]
    NSPWUS1 -.-> KVWUS4[pmees-im-test-ingest]
    NSPWUS1 -.-> KVWUS5[pmees-flight-ingest]
    NSPWUS1 -.-> KVWUS6[pmees-im-flight-ingest]
    NSPWUS1 -.-> KVWUS7[pmees-prod-ingest]
    NSPWUS1 -.-> KVWUS8[pmees-im-prod-ingest]
    NSPWUS1 -.-> KVWUS9[pkita-ops]
    NSPWUS1 -.-> KVWUS10[pmees-cb-test-kv1]
    NSPWUS1 -.-> KVWUS11[pmees-test-kv2]
    NSPWUS1 -.-> KVWUS12[pmees-test-kv2b]
    
    NSPWUS21 -.-> KVWUS2_1[internal-tools-cert-kv]
    NSPWUS21 -.-> KVWUS2_2[pmees-fast-test-kv1]
    
    NSPWUS31 -.-> KVWUS3_1[pmees-adoci-kv1]
    
    NSPEUS1 -.-> KVEUS1[pmees-prime-test-kv3]
    NSPEUS1 -.-> KVEUS2[pmees-fast-test-kv2]
    NSPEUS1 -.-> KVEUS3[pmees-flight-kv2]
    NSPEUS1 -.-> KVEUS4[pmees-prod-kv2]
    NSPEUS1 -.-> KVEUS5[pmees-test-kv3]
    NSPEUS1 -.-> KVEUS6[pmees-test-kv3b]
    
    NSPCUS2[NSP: nsp-centralus]
    NSPWUS22[NSP: nsp-westus2]
    NSPWUS32[NSP: nsp-westus3]
    
    Stage10 --> NSPCUS2
    Stage10 --> NSPWUS32
    Stage11 --> NSPWUS22
    Stage11 --> NSPWUS32
    
    NSPCUS2 -.-> KVCUS2_1[pmetb-kv3]
    NSPCUS2 -.-> KVCUS2_2[lab-scaas-cus]
    
    NSPWUS22 -.-> KVWUS2_3[pmetb-kv4]
    
    NSPWUS32 -.-> KVWUS3_2[pmetb-lxp-kv1]
    NSPWUS32 -.-> KVWUS3_3[lab-scaas-wus3]
    
    style PMETenant fill:#ffcc99,stroke:#cc6600,stroke-width:3px,color:#000
    style PMESub1 fill:#ffd9b3,stroke:#cc6600,stroke-width:2px,color:#000
    style PMESub2 fill:#ffd9b3,stroke:#cc6600,stroke-width:2px,color:#000
:::

## Security Boundaries

### 1. Tenant Boundaries

| Boundary | Tenant ID | Purpose | Trust Level |
|----------|-----------|---------|-------------|
| **MSFT Tenant** | `72f988bf-86f1-41af-91ab-2d7cd011db47` | Development and internal testing environments | Internal Dev/Test |
| **PME Tenant** | `975f013f-7f24-47e8-a7d3-abc4752bf346` | Production environments (Prime, Fast, IM, RS, SCaaS) | Production |

**Security Implications:**
- Cross-tenant isolation prevents credential leakage between dev and prod
- Separate identity providers and access controls
- Different compliance and auditing requirements

### 2. Subscription Boundaries

| Tenant | Subscription | ID | Purpose |
|--------|--------------|----|---------| 
| MSFT | Core-ES-Signing-Dev | `3f01c831-e426-4e17-99dd-de39d98c4ead` | Dev/Test resources |
| PME | Core-ES-Build-Signing-PME | `bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c` | Production resources (Prime, Fast, IM, RS rings) |
| PME | Core-ES-Build-Signing-Partners-PME | `72d58ce5-8aac-4a0f-95e4-773aaabddeae` | Production resources (SCaaS rings) |

**Security Implications:**
- Separate billing and cost tracking
- Independent resource quotas and limits
- Distinct RBAC policies per subscription
- Subscription-level resource locks and policies

### 3. Ring Boundaries

Rings provide progressive deployment isolation with manual approval gates:

#### MSFT Rings (Dev/Test Environment)
- **IngestMSFT**: Initial ingestion ring for MSFT tenant
- **DevCanary**: Early validation ring
- **DevPilot**: Pilot testing ring
- **DevHeavy**: Heavier load testing ring
- **FastMSFT**: Fast ring for MSFT tenant

#### PME Rings (Production Environment - Sequential)
1. **IngestPME** (Dogfood) - Stage 1
2. **PrimeRing1PME** - Stage 2
3. **PrimeRing2PME** - Stage 3
4. **FastRing1PME** - Stage 4
5. **FastRing2PME** - Stage 5
6. **IMRing1PME** - Stage 6
7. **IMRing2PME** - Stage 7
8. **RSRing1PME** - Stage 8
9. **RSRing2PME** - Stage 9
10. **SCaaSRing1PME** - Stage 10
11. **SCaaSRing2PME** - Stage 11

**Security Features:**
- **Manual Approval Required**: Each stage requires explicit approval before progression
- **Wait Duration**: Minimum 12-hour wait between stages for validation
- **Timeout**: 3-day timeout for manual approvals (P3D)
- **Ring-Specific NSP Profiles**: Each ring has its own NSP profile for policy isolation
- **Access Mode**: Currently "Learning" mode for all rings (not enforcing blocks yet)

### 4. Network Security Perimeter (NSP) Boundaries

NSPs provide network-level isolation for Key Vaults:

**NSP Configuration:**
- **Per-Region NSPs**: `nsp-<region>` (e.g., `nsp-westus3`, `nsp-centralus`)
- **Per-Ring Profiles**: Each ring has a dedicated profile within the NSP
- **Resource Association**: Key Vaults are associated with NSP profiles
- **Access Mode**: `Learning` (monitoring without enforcement)

**Future Enforcement Capability:**
- Can transition to `Enforced` mode per ring
- Supports inbound/outbound traffic rules
- Cross-perimeter access controls
- Private endpoint requirements

## Threat Analysis

### T1: Unauthorized Deployment Submission

**Threat**: Attacker with compromised credentials attempts to submit malicious deployments.

**Mitigations:**
- ✅ **Security Group Gating**: [Release Submitters group membership (CoreIdentity renewable) required to deploy](https://coreidentity.microsoft.com/manage/Entitlement/entitlement/windowsbuild-sybq)
- ✅ Production Deployment Approvals: PME Deployments require Approval Service approval from Core-ES-Build-Signing-Approvers
- ✅ **Service Tree Integration**: Role assignments tracked in [Service Tree](https://microsoftservicetree.com/services/34d1112d-5d33-4534-89fc-88a1bab58688/metadata/SecurityGroup_ReleaseSubmitters)
- ✅ **Azure DevOps Pipeline Security**: Pipeline runs in secured environment
- ✅ **Artifact Signing**: Service artifacts are versioned and tracked

**Residual Risk**: LOW - Multiple layers of authentication and authorization

---

### T2: Deployment Approval Bypass

**Threat**: Attacker attempts to skip manual approval gates and deploy directly to production rings.

**Mitigations:**
- ✅ **Mandatory Manual Approval**: Ev2 enforces manual approval at each stage
- ✅ **Separate Approver Group**: Release Approvers distinct from Submitters
- ✅ **12-Hour Wait Duration**: Validation period between stages
- ✅ **3-Day Approval Timeout**: Prevents indefinite pending deployments

**Residual Risk**: LOW - Strong separation of duties and time-based controls

---

### T3: Cross-Tenant Credential Leakage

**Threat**: Credentials or secrets from PME production tenant are exposed to MSFT dev tenant.

**Mitigations:**
- ✅ **Hard Tenant Boundary**: Different Microsoft Entra ID tenants (`72f988bf` vs `975f013f`)
- ✅ **Separate Subscriptions**: No shared subscription resources
- ✅ **Managed Identity Separation**: Ev2 uses tenant-scoped managed identities
- ✅ **Configuration Isolation**: Separate RolloutInfraConfig files per environment

**Residual Risk**: VERY LOW - Azure platform tenant isolation

---

### T4: Key Vault Data Exfiltration

**Threat**: Unauthorized access to Key Vault secrets during or after deployment.

**Mitigations:**
- ✅ **NSP Protection**: Network Security Perimeters restrict network access
- ✅ **Diagnostic Logging**: All Key Vault operations logged to Log Analytics
- ⚠️ **NSP Learning Mode**: Currently in Learning mode, not enforcing blocks
- ⚠️ **RBAC Authorization**: `enableRbacAuthorization: true` on all Key Vaults

**Residual Risk**: MEDIUM - Monitoring in place but not enforcing network restrictions

**Recommendation**: Transition NSP access mode from `Learning` to `Enforced` after validation period

---

### T5: Malicious Template Injection

**Threat**: Attacker modifies Bicep templates to deploy malicious resources or configurations.

**Mitigations:**
- ✅ **Source Control**: All templates in Git with full audit history
- ✅ **PR Review Process**: Changes require pull request approval
- ✅ **Pipeline Compilation**: Bicep compiled to ARM in controlled pipeline
- ✅ **Ev2 Validation**: Template validation before deployment
- ✅ **Version Control**: `version.txt` tracks all artifact versions

**Residual Risk**: LOW - Strong code review and pipeline controls

---

### T6: Ring Deployment Order Violation

**Threat**: Critical changes deployed to production rings before validation in lower rings.

**Mitigations:**
- ✅ **Stage Sequencing**: `StageMap.Prod.json` enforces deployment order
- ✅ **Ring Scope Definitions**: Each ring explicitly defined in rollout spec
- ✅ **Ev2 Orchestration**: Platform enforces progression rules
- ✅ **Manual Gates**: Cannot proceed without approval of prior stage

**Residual Risk**: VERY LOW - Platform-enforced ordering

---

### T7: NSP Profile Misconfiguration

**Threat**: Incorrect NSP profile associations allow unauthorized network access.

**Mitigations:**
- ✅ **Per-Ring Profiles**: `profileName: $ring()` ensures isolation
- ✅ **Scope Bindings Validation**: Configuration validated before deployment
- ✅ **Resource Association**: Explicit association in Bicep templates
- ⚠️ **Learning Mode**: Misconfigurations won't block traffic yet

**Residual Risk**: MEDIUM - Configuration errors won't be caught until enforcement mode

**Recommendation**: Implement additional validation checks in pipeline before compilation

---

### T8: Supply Chain Attack via Dependencies

**Threat**: Malicious code in Bicep/ARM dependencies or Ev2 tooling.

**Mitigations:**
- ✅ **Microsoft-Managed Ev2**: Ev2 service managed by Azure platform team
- ✅ **Native Azure ARM**: Using native Azure Resource Manager
- ✅ **Minimal External Dependencies**: Bicep templates use minimal modules
- ✅ **Pipeline Scanning**: Azure DevOps security scanning

**Residual Risk**: LOW - Reliance on Microsoft-managed services

---

### T9: Subscription Takeover

**Threat**: Complete compromise of subscription credentials allowing full control.

**Mitigations:**
- ✅ **Secure Access Workstation (SAW)**: Required for production access
- ✅ **Azure Defender**: Security monitoring and threat detection
- ✅ **Separate Test/Prod**: Production in different subscription/tenant
- ✅ **Service Tree Governance**: Access managed through Service Tree

**Residual Risk**: LOW - Enterprise security controls in place

---

## Security Recommendations

### Immediate Actions

1. **Enable NSP Enforcement Mode** (Priority: HIGH)
   - Transition from `Learning` to `Enforced` for production rings
   - Start with IngestPME, validate, then progress through rings
   - Document baseline traffic patterns first

2. **Implement Pre-Deployment Validation** (Priority: MEDIUM)
   - Add validation step in pipeline to check NSP configurations
   - Verify resource associations before compilation
   - Add automated tests for scope bindings

3. **Enable NSP Logging** (Priority: MEDIUM)
   - Complete HVT onboarding process
   - Enable logging configurations for traffic analysis
   - Configure alerts on anomalous patterns

### Long-Term Improvements

4. **Private Endpoint Migration** (Priority: MEDIUM)
   - Plan migration from NSP-only to private endpoints
   - Reduces public internet exposure
   - Aligns with zero-trust architecture

5. **Automated Compliance Validation** (Priority: LOW)
   - Implement Azure Policy for configuration drift detection
   - Automated compliance scanning in pipeline
   - Regular security posture assessments

6. **Disaster Recovery Testing** (Priority: MEDIUM)
   - Document and test rollback procedures
   - Regular DR drills for deployment pipeline
   - Break-glass access procedures documented

## Compliance Considerations

- **Data Residency**: Key Vaults deployed in specific regions for compliance
- **Audit Retention**: Log Analytics workspace retains logs per policy
- **Access Reviews**: Regular review of Security Group memberships
- **Change Management**: All changes tracked through Service Tree and ADO

## Conclusion

The ES Build Signing Key Vault Ev2 deployment implements strong security boundaries through:
- Tenant and subscription isolation
- Ring-based progressive deployment with manual gates
- Network Security Perimeters for network-level protection
- Comprehensive logging and monitoring
- Role-based access control with separation of duties

The primary risk area is the current NSP Learning mode, which should be transitioned to Enforced mode after sufficient validation data is collected.
