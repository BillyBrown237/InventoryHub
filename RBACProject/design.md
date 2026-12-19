
## Task 1: Learning Management System (LMS)

### 1. Roles and Responsibilities
* **Admin:** Oversees the LMS platform, manages user accounts and roles, configures system settings, and maintains course catalogs.
* **Instructor:** Creates and manages their own courses, uploads materials, grades assignments, and views rosters for enrolled students.
* **Student:** Accesses enrolled courses, submits assignments, and views their own grades and feedback.
* **Guest:** Explores public course descriptions and catalogs without enrolling or accessing student data.

### 2. Permissions and Justifications
* **Admin**
  * *Manage users, roles, and system settings* — Required to onboard staff/students, enforce access policies, and maintain platform stability.
  * *Create, edit, archive, and assign courses* — Needed for catalog governance and resolving orphaned courses.
  * *View platform audit logs* — Supports troubleshooting and security monitoring.
* **Instructor**
  * *Create/edit own courses and assignments* — Enables curriculum delivery without altering other instructors' courses.
  * *View enrolled students (for assigned courses)* — Needed to track attendance and participation while isolating other classes.
  * *Grade assignments and publish feedback* — Core teaching responsibility; restricted to their own course sections.
* **Student**
  * *View enrolled courses and materials* — Needed to participate in active classes.
  * *Submit own assignments* — Required to complete coursework.
  * *View own grades* — Supports academic tracking while preventing access to peers' scores or grading rubrics.
* **Guest**
  * *View public course catalog/descriptions* — Allows prospective learners to evaluate offerings safely.
  * *No write, enrollment, or PII access* — Prevents spam enrollments and protects student privacy.

### 3. RBAC Summary Table (LMS)

| Role | Core Permissions | Scope / Constraints |
| :--- | :--- | :--- |
| **Admin** | Full user/role/setting management, course CRUD, view audit logs | System-wide |
| **Instructor** | Manage own courses/assignments, view roster, grade & comment | Assigned courses only |
| **Student** | View materials, submit assignments, view grades | Enrolled courses & own records |
| **Guest** | View public catalog/descriptions | Public data only (read-only) |

### 4. Design Notes
* **Role boundaries:** Separate platform administration from teaching and learning so a compromised student or guest account cannot escalate privileges.
* **Least privilege:** Scoped ownership (`assigned courses`, `own submissions`) prevents cross-class tampering and protects PII.

## SafeVault Input and Query Security

The user API validates usernames and email addresses with request data annotations and rejects markup rather than trying to strip characters. Passwords are stored as password hashes. User lookups use Entity Framework Core LINQ, which sends user values as query parameters rather than concatenating them into SQL. Responses are JSON and do not render user values as HTML; any future HTML UI must use contextual output encoding at the rendering sink. Development uses an in-memory store; other environments require a configured SQL Server connection string.

Registration always assigns the `User` role; the caller cannot choose their role. Login puts the persisted role in the signed JWT, and `/api/admin/dashboard` requires the `Admin` role. Production admin accounts must be provisioned through a trusted administrative process rather than public registration.

Run `dotnet test RBACProject.Tests/RBACProject.Tests.csproj` to exercise markup validation on registration and login fields, SQL-injection login attempts, credential verification, token roles, and admin authorization. Development mode seeds the original `admin` and `user` demo accounts; use strong, unique credentials and replace the development setup before deploying.

---

## Task 2: Retail Bank

### 1. Roles and Responsibilities
* **Admin:** Manages system configuration, user/role administration, and account lifecycle policies. *(Note: In high-security banking, production deployments often split Admin from direct fund movement via segregation of duties, though the scenario groups account/transaction management here.)*
* **Teller:** Handles everyday branch transactions (deposits, withdrawals, transfers) and checks minimal account status needed to verify balances.
* **Auditor:** Reviews transaction ledgers, system logs, and compliance trails to detect anomalies or policy violations.
* **Customer:** Monitors personal balances, reviews own transaction history, and initiates permitted self-service actions.

### 2. Permissions and Justifications
* **Admin**
  * *Manage users, roles, and security settings* — Required to provision staff, revoke access, and maintain controls.
  * *Manage account metadata and overrides* — Supports account openings, closures, and exception handling.
  * *Read/export audit logs (with dual-control where applicable)* — Needed for operational governance.
* **Teller**
  * *Process deposits, withdrawals, and transfers* — Core branch service capability.
  * *View basic account status/available balance* — Needed to prevent overdrafts without exposing full historical statements or SSNs/tax IDs.
* **Auditor**
  * *Read transaction logs, timestamps, and system/access logs* — Required for reconciliation, fraud investigation, and regulatory audits.
  * *Mask/redact PII (e.g., SSNs, full card numbers)* — Prevents unnecessary exposure of sensitive customer details during reviews.
* **Customer**
  * *View own account balances and transaction history* — Enables personal financial management.
  * *Initiate own transfers/payments (subject to limits/MFA)* — Supports self-service banking while blocking changes to other accounts or system settings.

### 3. RBAC Summary Table (Retail Bank)

| Role | Core Permissions | Scope / Constraints |
| :--- | :--- | :--- |
| **Admin** | Manage users/roles/settings, account lifecycle & overrides | System-wide (prefer maker-checker) |
| **Teller** | Execute deposits/withdrawals/transfers, check balance status | Active branch queues; no full history |
| **Auditor** | Read transaction & system/access logs | Read-only; PII masked/redacted |
| **Customer** | View balances/history, initiate transfers | Own accounts only |

### 4. Design Notes
* **Segregation of duties & auditability:** Tellers can move money within limits without full history access; Auditors can inspect trails without mutating records.
* **Data protection:** Masking sensitive identifiers for Auditors and scoping Customers strictly to their own accounts reduces fraud and breach impact.