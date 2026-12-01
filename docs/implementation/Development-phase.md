# EAOS Development Phases

**Document:** Development-phase.md\
**Date:** 22 November 2026\
**Purpose:** Master development-phase roadmap for the EAOS Initial
Working Project.

------------------------------------------------------------------------

## 1. Roadmap Overview

EAOS development is organized into five major phases. Each phase
contains individually scoped development tasks. A phase or task
appearing in this roadmap does not, by itself, authorize implementation.
Every implementation task requires an approved specification and exact
file manifest.

  -----------------------------------------------------------------------
  Phase             Name              Objective         Current status
  ----------------- ----------------- ----------------- -----------------
  1                 Architecture      Establish and     Baseline
                    Freeze            maintain one      established
                                      authoritative     
                                      architecture and  
                                      development       
                                      baseline          

  2                 Repository and    Establish the     Initial
                    Project           working           foundation
                    Foundation        repository,       established
                                      solution,         
                                      application       
                                      foundations and   
                                      development       
                                      environment       

  3                 EAOS Core         Build the common  Planned
                    Foundation        platform services 
                                      required by EAOS  
                                      applications      

  4                 EAOS Engines      Build reusable    Planned
                                      engines shared by 
                                      EAOS applications 

  5                 Web Studio and    Build the visual  Planned
                    Applications      development       
                                      environment and   
                                      applications on   
                                      the EAOS          
                                      foundation        
  -----------------------------------------------------------------------

## 2. Phase 1 --- Architecture Freeze

**Objective:** Establish one authoritative architecture and development
baseline.

### Scope

-   Finalize EAOS architecture and technical decisions.
-   Freeze the repository and solution structure.
-   Define module boundaries and coding conventions.
-   Establish development standards and governance.
-   Maintain the authoritative architecture documents, Master Plan,
    implementation register and changelog.

### Baseline

-   Architecture v1.1 is the approved baseline.
-   Architecture v1.2 is the current clarification/addendum and takes
    precedence where it clarifies or corrects v1.1.

**Status:** Baseline established.

## 3. Phase 2 --- Repository and Project Foundation

**Objective:** Establish the working EAOS repository and application
foundations.

### Scope

-   EAOS solution and project structure.
-   React + TypeScript frontend foundation.
-   ASP.NET Core / .NET 10 backend foundation.
-   DruChi Studio application shell.
-   Shared frontend foundations.
-   DruChi Elements component foundation.
-   Initial application configuration.
-   SQL Server integration and backend foundations.
-   Build, test and development environment setup.

### Completed foundation work

-   **EAOS-DEV-001:** Initial working project package.
-   **EAOS-DEV-002:** Platform App Configuration persistence in
    `SaaSManagementDB`, SaaS Management API and DruChi Studio
    integration.

EAOS-DEV-002 was accepted and closed by the owner on 22 November 2026,
based on verification report `EAOS-RPT-20261122-002`.

**Status:** Initial foundation established. Remaining work must be
tracked through separately approved tasks.

## 4. Phase 3 --- EAOS Core Foundation

**Objective:** Build the common platform services required by all EAOS
applications.

  -----------------------------------------------------------------------
  Development area                    Scope
  ----------------------------------- -----------------------------------
  Identity and Access                 Sign-in, users, roles and
                                      permissions

  Tenant Management                   Tenant registration and management

  Configuration Management            Platform, application and tenant
                                      settings

  Database Abstraction                Database connections and
                                      data-access foundations

  Metadata Registry                   Application, module and component
                                      metadata

  Module Management                   Module registration and lifecycle

  Plugin Management                   Plugin registration and
                                      availability

  Logging and Auditing                Application logs, activity tracking
                                      and audit records
  -----------------------------------------------------------------------

**Expected outcome:** A functional platform foundation on which EAOS
applications can operate.

The order, boundaries and acceptance criteria for these areas must be
defined in the relevant approved task specifications.

## 5. Phase 4 --- EAOS Engines

**Objective:** Build reusable engines so common capabilities do not need
to be implemented separately in every application.

  -----------------------------------------------------------------------
  Engine                              Responsibility
  ----------------------------------- -----------------------------------
  UI Rendering Engine                 Render reusable UI components and
                                      layouts

  Form Engine                         Dynamic forms, fields, validation
                                      and submission

  Report Engine                       Report definitions, execution and
                                      rendering

  Workflow Engine                     Workflow definitions and execution

  Rules Engine                        Business rules and conditions

  Expression Engine                   Expressions, calculations and
                                      evaluation

  Query Engine                        Dynamic query building and
                                      execution

  Theme Engine                        Shared theme tokens, styles and
                                      branding

  Offline Synchronization Engine      Offline data handling and
                                      synchronization
  -----------------------------------------------------------------------

**Expected outcome:** Reusable platform engines that can serve Studio,
CMS, ERP and other EAOS applications.

Engine dependencies and implementation order must be confirmed in
approved specifications. This roadmap does not authorize parallel or
premature implementation.

## 6. Phase 5 --- Web Studio and Applications

**Objective:** Build the visual development environment and applications
using the EAOS foundation.

### 6.1 DruChi Studio

-   Application administration.
-   Configuration management.
-   Module and plugin management.
-   Developer tools.

### 6.2 DruChi Elements

-   Granular UI component library.
-   Component properties and variants.
-   Industry-specific components.
-   Reusable blocks and sections.

### 6.3 Visual Layout Builder

-   Drag-and-drop layout building.
-   Page and section composition.
-   Component configuration.
-   Responsive layouts.

### 6.4 Theme Designer

-   Shared theme tokens.
-   Branding and color configuration.
-   Admin and CMS theme designers.
-   Theme preview and application.

### 6.5 Applications

-   CMS and website builder.
-   ERP applications.
-   Industry-specific applications.
-   E-commerce and other business applications.

**Expected outcome:** Users can configure and build applications through
EAOS Studio rather than developing every application from scratch.

## 7. Recommended Execution Sequence

The recommended high-level sequence is:

1.  Maintain the architecture and repository baseline.
2.  Complete the approved repository and project foundation tasks.
3.  Build the EAOS Core Foundation.
4.  Build the reusable EAOS Engines.
5.  Build Web Studio capabilities and applications on the completed
    foundations.

This is a roadmap sequence, not blanket implementation approval.
Dependencies and task order must be confirmed as each task is specified.

## 8. Immediate Next Development Task

### EAOS-DEV-003 --- DruChi Elements

**Status:** Specification and owner approval required.

Before implementation, prepare: 1. Detailed requirements and acceptance
criteria. 2. Component architecture and contracts. 3. Exact files
permitted to be created or modified. 4. Bounded implementation sequence.
5. Unit and integration test requirements. 6. Verification and handoff
requirements.

Full-width layout is a separate task. It must not be added to
EAOS-DEV-003 unless separately specified and explicitly approved.

## 9. Mandatory Development Governance

These rules apply to every EAOS development task:

1.  Work on one bounded development task at a time.
2.  Do not implement without an approved specification and exact file
    manifest.
3.  Preserve the existing repository, solution structure and approved
    architecture.
4.  Record requirements, decisions, files changed, API/database
    contracts, tests and verification results.
5.  Independently verify completed work and record the evidence in a
    development report.
6.  Obtain the owner's explicit acceptance before marking a task
    accepted and closed or updating its accepted status in governance
    records.
7.  Do not start the next task merely because it appears in the roadmap
    or implementation register.
8.  Treat separately scoped work, including full-width layout, as a
    separate task requiring its own approval.
9.  Keep end-user UI messages in plain, understandable language. Avoid
    internal engineering terminology in messages shown to end users.
10. Keep the changelog, current-state document and implementation
    register consistent with the accepted work.

## 10. Task and Report Identification

Use the following identifiers consistently:

-   **Development tasks:** `EAOS-DEV-XXX`
-   **Verification reports:** `EAOS-RPT-YYYYMMDD-XXX`

Each task should have a traceable specification, approved file manifest,
implementation record, test evidence, verification report and owner
decision.

------------------------------------------------------------------------

**Roadmap control:** This document defines the high-level EAOS
development phases. It does not replace the approved architecture,
Master Plan, task specifications or implementation governance records.
Where a task specification or approved architecture defines a more
precise requirement, follow the authoritative approved document.
