<p align="center">
  <img src="Datatrace.Wpf/Assets/logo.png" alt="Datatrace Logo" width="170" />
</p>

<h1 align="center">Datatrace</h1>

<p align="center">
  Sistema de gestión y análisis de telemetría de contenedores con API REST, persistencia dual (Memoria y MySQL) y consultas en lenguaje natural mediante MCP.
</p>

---

## Estructura del proyecto

* **`Datatrace.Shared`**: Modelos de dominio (`TaskTelemetry`), DTOs de autenticación/MCP e interfaz `IDataRepository`[cite: 1].
* **`Datatrace.Backend`**: API REST en ASP.NET Core con seguridad JWT, importación de datasets CSV, repositorios intercambiables y enrutador MCP híbrido (LINQ + Groq AI)[cite: 1].
* **`Datatrace.Client`**: Librería cliente HTTP reutilizable para consumir los endpoints de la API[cite: 1].
* **`Datatrace.ConsoleApp`**: Cliente de consola con menú interactivo para login, carga de CSV, operaciones CRUD y consultas MCP[cite: 1].
* **`Datatrace.Wpf`**: Aplicación de escritorio Windows con interfaz MDI (Login JWT, Configuración de persistencia, vista Master-Detail y pantalla MCP)[cite: 1].

---

## Configuración previa (`.env`)

Antes de levantar los contenedores, crea un archivo `.env` en la raíz del proyecto con las variables necesarias:

```env
MYSQL_ROOT_PASSWORD=TuPasswordRoot
MYSQL_DATABASE=datatrace_db
MYSQL_USER=datatrace_user
MYSQL_PASSWORD=TuPasswordUser

DEFAULT_MODE=Connected

JWT_SECRET_KEY=Clave_Secreta_JWT_Minimo_32_Caracteres!
JWT_ISSUER=DatatraceBackend
JWT_AUDIENCE=DatatraceClients
JWT_EXPIRY_MINUTES=60

MCP_ROUTING_MODE=Hybrid
MCP_LLM_API_URL=[https://api.groq.com/openai/v1/chat/completions](https://api.groq.com/openai/v1/chat/completions)
MCP_LLM_MODEL=llama-3.3-70b-versatile
MCP_LLM_API_KEY=Tu_Api_Key_De_Groq