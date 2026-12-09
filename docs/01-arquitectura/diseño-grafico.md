# Login y menú — lab PAQ-GAUSS (modo agente)

```mermaid
sequenceDiagram
  participant UI as "Frontend :5173"
  participant API as "Laravel :8000"
  participant RDS as RDS PAQSYSTEMS
  participant GW as "PaqGateway :5100"
  participant AG as PaqAgent PC local
  participant SQL as PAQ-GAUSS Diccionario

  UI->>API: POST /auth/login + X-Paq-Cliente paqgauss
  API->>RDS: EmpresaConexion activa (catálogo)
  Note over RDS: agent_id paqgauss-agent-01, sin host SQL
  API->>GW: auth.login / menu.authorized
  GW->>AG: job al agente registrado
  AG->>SQL: PAQ_Auth_Login, PAQ_User_Menu_Authorized
  SQL-->>AG: user, permisos, pq_menus...
  AG-->>API: payload
  API-->>UI: token agw. + snapshot menú
```