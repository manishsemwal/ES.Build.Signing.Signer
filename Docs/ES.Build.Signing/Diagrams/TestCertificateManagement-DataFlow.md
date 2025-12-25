# Test Certificate Management Data Flow

This Mermaid diagram illustrates the certificate lifecycle from generation through deployment.

::: mermaid
%%{init: {'theme':'base', 'themeVariables': { 'edgeLabelBackground':'#ffffff', 'primaryColor':'#cfe2f3', 'primaryTextColor':'#000', 'lineColor':'#000000', 'arrowheadColor':'#000000'}}}%%
flowchart TD
    %% Approval Gates
    Approver1["🔐 Authorized Release Submitter<br/>Approval to Trigger Pipeline"]
    Approver2["🔐 Authorized Release Submitter<br/>Approval to Merge"]
    Approver3["🔐 Authorized Release Submitter<br/>Approval to Deploy"]
    
    %% OneBranch Pipeline Context
    subgraph OneBranch ["OneBranch Release Pipeline"]
        CertReq["Certificate Requester"]
        GenReq["Generate Certificate Requests"]
        GetESRP["Get ESRP/PKITA Auth Cert"]
        SubmitReq["Submit to CALM/MSPKI"]
        GetSigned["Get Signed Public Certs"]
        UploadSelfSigned["Upload Self-Signed Private Keys"]
        UploadWindows["Upload Windows Test Certs"]
        DeployCerts["Deploy to Production KVs"]
    end
    
    %% CALM / MSPKI System
    subgraph CALMSystem ["CALM / MSPKI Service"]
        AuthSubmitter["Authorized Submitter"]
        OfflineCA["Offline CA"]
        MSPKIIssued["Issue Signed Certificate"]
    end
    
    %% ESRP/PKITA Auth
    subgraph ESRPAuthKV ["ESRP/PKITA Auth Key Vault"]
        EsrpCert["ESRP/PKITA Request Sign Cert"]
    end
    
    %% Azure Tenants
    subgraph MSFTTenant ["MSFT Tenant - PPE/Non-prod"]
        MSFTStaging["MSFT Staging KV"]
        ICKV["IC Key Vaults"]
    end
    
    subgraph PMETenant ["PME Tenant - Production"]
        PMEStaging["PME Staging KV"]
        PRODKV["Production Key Vaults"]
    end
    
    %% Certificate Requester Operations Flow
    Approver1 -->|Triggers Pipeline| CertReq
    CertReq --> GenReq
    GenReq --> UploadSelfSigned
    UploadSelfSigned -->|Self-signed private keys - Key Vault UAMI| MSFTStaging
    UploadSelfSigned -->|Self-signed private keys - Key Vault UAMI| PMEStaging
    UploadSelfSigned --> GetESRP
    GetESRP -->|Get cert - Key Vault UAMI| EsrpCert
    EsrpCert -.->|Authenticate to CALM - CALM UAMI| SubmitReq
    SubmitReq -.-> AuthSubmitter
    AuthSubmitter --> OfflineCA
    OfflineCA --> MSPKIIssued
    MSPKIIssued -.-> Approver2
    Approver2 -->|Approves Download| GetSigned
    
    %% Deployment Flows
    GetSigned --> UploadWindows
    UploadWindows -->|Merge in staging - Key Vault UAMI| MSFTStaging
    UploadWindows -->|Merge in staging - Key Vault UAMI| PMEStaging
    
    MSFTStaging -->|Merged certs| ICKV
    PMEStaging -->|Merged certs| PRODKV
    
    UploadWindows --> Approver3
    Approver3 -->|Approves Deployment| DeployCerts
    DeployCerts -->|Deploy - Key Vault UAMI| ICKV
    DeployCerts -->|Deploy - Key Vault UAMI| PRODKV
    
    %% Styling for trust boundaries
    style OneBranch fill:#cfe2f3,stroke:#0b5394,stroke-width:3px,color:#000
    style CALMSystem fill:#d9ead3,stroke:#38761d,stroke-width:2px,stroke-dasharray: 5 5,color:#000
    style ESRPAuthKV fill:#fff2cc,stroke:#bf9000,stroke-width:2px,stroke-dasharray: 5 5,color:#000
    style MSFTTenant fill:#d9d2e9,stroke:#351c75,stroke-width:2px,stroke-dasharray: 5 5,color:#000
    style PMETenant fill:#f4cccc,stroke:#990000,stroke-width:2px,stroke-dasharray: 5 5,color:#000
    
    %% Styling for key components
    style CertReq fill:#9fc5e8,stroke:#073763,stroke-width:2px,color:#000
    style AuthSubmitter fill:#b6d7a8,stroke:#1e4620,stroke-width:2px,color:#000
    style OfflineCA fill:#ffe599,stroke:#7f6000,stroke-width:2px,color:#000
    style EsrpCert fill:#f9cb9c,stroke:#783f04,stroke-width:2px,color:#000
    
    %% Styling for approval gates
    style Approver1 fill:#ffd966,stroke:#bf9000,stroke-width:3px,color:#000
    style Approver2 fill:#ffd966,stroke:#bf9000,stroke-width:3px,color:#000
    style Approver3 fill:#ffd966,stroke:#bf9000,stroke-width:3px,color:#000
::: 

## Legend

- **<span style="color:#0b5394">Blue boxes</span>**: OneBranch Release Pipeline operations
- **<span style="color:#38761d">Green boxes</span>**: CALM / MSPKI Service components
- **<span style="color:#bf9000">Yellow boxes</span>**: Approval gates requiring Authorized Release Submitter
- **<span style="color:#783f04">Orange boxes</span>**: ESRP/PKITA authentication certificates
- **<span style="color:#351c75">Purple boxes</span>**: MSFT Tenant (PPE/Non-prod) Key Vaults
- **<span style="color:#990000">Red boxes</span>**: PME Tenant (Production) Key Vaults

**Managed Identities:**
- **CALM UAMI** in arrow labels: User-Assigned Managed Identity - authenticates exclusively to CALM/MSPKI
- **Key Vault UAMI** in arrow labels: User-Assigned Managed Identity - performs all Azure Key Vault operations

## Key Flow Steps

1. **Approval Gate 1**: Authorized Release Submitter approves pipeline trigger
2. **Generate Requests**: Certificate Requester creates certificate requests
3. **Upload Self-Signed**: Private keys preserved in staging vaults
4. **CALM Authentication**: ESRP/PKITA cert used to authenticate to CALM / MSPKI
5. **Certificate Issuance**: Offline CA signs certificates through CALM service
6. **Approval Gate 2**: Authorized Release Submitter approves merge operation
7. **Merge Certificates in Staging**: Staging AKV combines CALM-issued public certs with self-signed private keys
8. **Approval Gate 3**: Authorized Release Submitter approves deployment
9. **Deploy to Production**: Certificates deployed to IC vaults (MSFT) or Production vaults (PME)
