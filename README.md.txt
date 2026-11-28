AA01 - Sistema Distribuido de Autenticación y Seguridad
1. Descripción
Este proyecto implementa un sistema distribuido de autenticación y
seguridad para una aplicación comercial basada en microservicios. La
solución está formada por tres APIs independientes desarrolladas con
ASP.NET Core Web API, SQL Server, Entity Framework Core, ASP.NET Core
Identity, JWT e IHttpClientFactory.
- Auth.Api: identidad, credenciales, roles, autenticación local,
  Google/OpenID Connect, JWT y recuperación de contraseña.
- Usuarios.Api: creación, consulta y modificación de perfiles.
- Notificaciones.Api: envío de correos y registro de envíos.
Cada API tiene su propia base de datos y sus propios controladores. No
se comparten DbContext ni se consultan directamente las tablas de otro
servicio.
2. Objetivo
Diseñar, implementar, integrar y probar tres APIs independientes con
bases de datos separadas aplicando:
- ASP.NET Core Web API.
- SQL Server.
- Entity Framework Core.
- ASP.NET Core Identity.
- JWT Bearer.
- Google/OpenID Connect.
- IHttpClientFactory.
- Comunicación HTTP/JSON.
- Autorización por roles.
- Recuperación segura de cuentas mediante correo electrónico real.
3. Arquitectura
Cliente / Swagger / Postman / Navegador
                  |
                  v
             Auth.Api
        / Registro / Login
        / JWT / Roles
        / Google OIDC
        / Recuperación
             /                   /                    v           v
     Usuarios.Api   Notificaciones.Api
       Perfiles          Correos
       UsuariosDB     NotificacionesDB
Responsabilidades
  Servicio                Responsabilidad         Base de datos
  Auth.Api                Identidad,              AuthDB
credenciales, roles,
JWT y recuperación      

  Usuarios.Api            Perfiles y datos        UsuariosDB
personales              
Notificaciones.Api      Envío y registro de     NotificacionesDB
correos
Los servicios utilizan UsuarioId como identificador compartido, sin
claves foráneas entre bases de datos.
4. Estructura
AA01-SeguridadDistribuida/
├── Auth.Api/
├── Usuarios.Api/
├── Notificaciones.Api/
├── Postman/
│   └── AA01_Postman_Auth_Usuarios_Notificaciones.json
├── README.md
└── .gitignore
Cada API mantiene sus propios Controllers, Data, DTOs, Models,
Services, migraciones, Program.cs y configuración.
5. Auth.Api
Auth.Api es el servicio central de identidad.

Funciones:
- Registro.
- Login local.
- ASP.NET Core Identity.
- Hash seguro de contraseñas.
- Roles Cliente y Administrador.
- JWT.
- Bloqueo por intentos fallidos.
- Recuperación de contraseña.
- Google/OpenID Connect.
- Administración de usuarios.
La base de datos correspondiente es AuthDB.
6. Usuarios.Api
Usuarios.Api administra la información del perfil.

Funciones:
- Crear el perfil después del registro.
- Consultar el perfil propio.
- Modificar datos personales permitidos.
- Validar JWT.
- Aplicar autorización por propietario o Administrador.
La base de datos correspondiente es UsuariosDB.
7. Notificaciones.Api
Notificaciones.Api administra las notificaciones por correo.

Funciones:
- Correo de bienvenida.
- Correo de recuperación.
- Registro del estado de los envíos.
- Persistencia en NotificacionesDB.
Los tokens de recuperación no deben almacenarse en NotificacionesDB.

Los endpoints internos deben estar protegidos y no deben quedar abiertos
al público.
8. Comunicación entre APIs
La comunicación se realiza mediante HTTP/JSON usando
IHttpClientFactory.
Auth.Api
   |
   +---- HTTP/JSON ----> Usuarios.Api
   |
   +---- HTTP/JSON ----> Notificaciones.Api
Los clientes HTTP deben utilizar BaseAddress, Timeout, DTOs,
validación de respuestas y manejo razonado de excepciones.

No se permite consultar directamente las bases de datos de otros
servicios.
9. Flujo de registro
Cliente
   |
   v
Auth.Api valida datos
   |
   v
Crea identidad + rol Cliente
   |
   v
Usuarios.Api crea perfil
   |
   v
Notificaciones.Api envía bienvenida
Si Usuarios.Api falla, Auth.Api no debe informar un registro exitoso
cuando el perfil obligatorio no fue creado.
10. Login y JWT
Auth.Api valida correo, contraseña y estado de la cuenta mediante
Identity.

Si las credenciales son correctas:
Correo + contraseña
        |
        v
    Auth.Api
        |
        v
      Identity
        |
        v
      JWT
Las APIs protegidas deben validar firma, issuer, audience y expiración.

En Postman se utiliza:
Authorization: Bearer TOKEN
11. Roles
Cliente
Puede registrarse, autenticarse, recuperar su cuenta y consultar o
modificar su propio perfil.

No puede gestionar otros usuarios, cambiar roles ni acceder a funciones
administrativas.
Administrador
Puede listar usuarios, gestionar roles y habilitar o deshabilitar
cuentas según las operaciones implementadas.

El registro público y Google asignan Cliente por defecto. Google
nunca debe asignar automáticamente Administrador.
12. Google/OpenID Connect
El flujo externo utiliza:
- openid
- email
- profile
Proceso:
Usuario -> Auth.Api -> Google
                    |
                    v
             Identidad validada
                    |
                    v
              Usuario local
                    |
                    v
                 Cliente
                    |
                    v
              JWT propio
Auth.Api debe validar la identidad externa y relacionarla mediante el
identificador estable del proveedor. Después emite el JWT propio de la
aplicación.

El token de Google no sustituye automáticamente al JWT de la aplicación.
13. Recuperación de contraseña
Solicitud
   |
   v
Auth.Api genera token temporal
   |
   v
Notificaciones.Api
   |
   v
Correo real
   |
   v
Usuario utiliza enlace
   |
   v
Auth.Api valida token
   |
   v
Nueva contraseña
La respuesta inicial debe ser genérica y no revelar si un correo existe.

El token debe ser temporal, de un solo uso y rechazarse si está vencido,
alterado o reutilizado.
14. Seguridad
Las contraseñas se gestionan mediante ASP.NET Core Identity. No se
utiliza texto plano, cifrado reversible ni SHA-256 directo para
almacenar contraseñas.

Los secretos deben mantenerse fuera del repositorio:
- Clave JWT.
- Client Secret de Google.
- Contraseñas SMTP.
- API Keys.
- Contraseña del administrador.
- Tokens activos.
Se recomienda utilizar User Secrets o variables de entorno.
15. Configuración local
Ejemplo de puertos:
Auth.Api             https://localhost:7001
Usuarios.Api         https://localhost:7002
Notificaciones.Api  https://localhost:7003
Si Visual Studio utiliza otros puertos, deben actualizarse las variables
de Postman y las configuraciones de BaseAddress.
16. Bases de datos
Auth.Api             -> AuthDB
Usuarios.Api         -> UsuariosDB
Notificaciones.Api   -> NotificacionesDB
Cada servicio administra únicamente su propia persistencia.
17. Migraciones
Cada proyecto debe aplicar sus propias migraciones.

Ejemplo:
Add-Migration InitialIdentity
Update-Database
El mismo procedimiento se aplica en Usuarios.Api y Notificaciones.Api
utilizando el DbContext correspondiente.
18. Postman
La colección se encuentra en:
Postman/AA01_Postman_Auth_Usuarios_Notificaciones.json
Incluye solicitudes para:
Auth.Api
- Registrar Cliente.
- Login Cliente.
- Consultar usuario autenticado.
- Login incorrecto.
- Solicitar recuperación.
- Restablecer contraseña.
- Google Login.
- Listar usuarios.
- Cambiar estado.
- Cambiar rol.
- Cambiar contraseña.
Usuarios.Api
- Consultar perfil.
- Actualizar perfil.
- Consultar perfil por UsuarioId.
- Acceso sin JWT.
- JWT inválido.
Notificaciones.Api
- Correo de bienvenida.
- Correo de recuperación.
- Consultar envíos.
- Intento de envío sin autorización.
19. Variables de Postman
Las principales variables son:
authUrl
usuariosUrl
notificacionesUrl
token
usuarioId
correoPrueba
passwordPrueba
adminCorreo
adminPassword
resetToken
No deben colocarse secretos reales en la colección que se sube al
repositorio.
20. Pruebas requeridas
  N.º                     Prueba                  Resultado esperado
  1                       Registro válido         Usuario y perfil
creados con Cliente

  2                       Correo duplicado        Registro rechazado

  3                       Login correcto          JWT válido

  4                       Login incorrecto        Rechazo y bloqueo por
intentos

  5                       Perfil sin token        HTTP 401

  6                       Acceso no autorizado    HTTP 403 o rechazo
equivalente

  7                       Administrador modifica  Cambio persistido
cuenta                  

  8                       Google Login            JWT local y rol Cliente

  9                       Google inválido         No se crea sesión

  10                      Recuperación            Correo real recibido

  11                      Token                   Restablecimiento
vencido/reutilizado     rechazado

  12                      Usuarios.Api detenido   Error controlado

  13                      Notificaciones.Api      Fallo controlado sin
detenido                divulgar token

  14                      Timeout                 Solicitud manejada

  15                      Notificaciones sin      Solicitud bloqueada
autorización            
16                      Cambio de contraseña    No cambia la contraseña
incorrecto
21. Ejecución
1. SQL Server
Verificar que SQL Server esté disponible y crear/aplicar:
AuthDB
UsuariosDB
NotificacionesDB
2. Configuración
Configurar localmente las cadenas de conexión, JWT, Google, SMTP y
credenciales administrativas.
3. Ejecutar Auth.Api
Iniciar el proyecto y comprobar Swagger.
4. Ejecutar Usuarios.Api
Iniciar el proyecto y comprobar que pueda recibir solicitudes desde
Auth.Api.
5. Ejecutar Notificaciones.Api
Iniciar el proyecto y comprobar la configuración del correo.
6. Ejecutar Postman
Importar la colección y probar:
Registro
   ↓
Login
   ↓
JWT
   ↓
Perfil
   ↓
Administración
   ↓
Recuperación
   ↓
Pruebas de seguridad
Google se demuestra desde navegador.
22. Manejo de fallos
El sistema debe controlar:
- Timeout de HttpClient.
- Caída de Usuarios.Api.
- Caída de Notificaciones.Api.
- JWT inválido.
- Token vencido.
- Acceso sin autorización.
- Credenciales incorrectas.
No se deben mostrar stack traces, contraseñas, secretos o tokens de
recuperación en las respuestas o logs.

No se debe fabricar un HTTP 504 si no existe un gateway que lo genere.
23. Componentes que no se utilizan
La actividad indica que para este primer bimestre no se requiere:
- RabbitMQ.
- API Gateway/YARP.
- Docker.
- Azure.
- Despliegue público.
24. Entregables
El repositorio debe incluir:
1. Auth.Api.
2. Usuarios.Api.
3. Notificaciones.Api.
4. Scripts SQL o migraciones.
5. README.
6. Diagrama de arquitectura.
7. Datos ficticios.
8. Configuración sin secretos.
9. Colección Postman exportada.
10. PDF de uso responsable de IA, prompts y fuentes.
Nombre sugerido:
DIST-[PARALELO]-B1-AA01-SeguridadDistribuida-[ApellidoNombre]
25. Tecnologías
- C#
- ASP.NET Core Web API
- .NET
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- JWT Bearer
- Google/OpenID Connect
- IHttpClientFactory
- HTTP/JSON
- Swagger/OpenAPI
- Postman
- SMTP o API de correo
26. Buenas prácticas
El proyecto aplica separación de responsabilidades, bases de datos
independientes, autenticación centralizada, autorización por roles,
validación en servidor, hash seguro, JWT con expiración, comunicación
HTTP entre servicios, manejo de errores, protección de endpoints
internos y protección de secretos.
27. Referencias técnicas indicadas por la actividad
- Google Identity - OpenID Connect:
  https://developers.google.com/identity/openid-connect/openid-connect
- Microsoft Learn - Google en ASP.NET Core:
  https://learn.microsoft.com/aspnet/core/security/authentication/social/google-logins
- Microsoft Learn - JWT Bearer:
  https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- Microsoft Learn - IHttpClientFactory:
  https://learn.microsoft.com/aspnet/core/fundamentals/http-requests
- Microsoft Learn - TOTP:
  https://learn.microsoft.com/aspnet/core/security/authentication/mfa
28. Estado
  Componente                Estado
  Auth.Api                  En desarrollo/pruebas
Usuarios.Api              En desarrollo/pruebas
Notificaciones.Api        En desarrollo/pruebas
AuthDB                    Configuración requerida
UsuariosDB                Configuración requerida
NotificacionesDB          Configuración requerida
JWT                       Configurado
Roles                     Cliente / Administrador
Google OIDC               Configuración requerida
Recuperación por correo   Configuración requerida
Postman                   Colección preparada
README                    Documentado
29. Conclusión
El proyecto implementa una arquitectura distribuida de autenticación y
seguridad donde cada servicio mantiene una responsabilidad y una
persistencia independiente.

Auth.Api concentra la identidad, credenciales, roles y JWT. Usuarios.Api
administra los perfiles y Notificaciones.Api se encarga del envío y
registro de correos.

La comunicación se realiza mediante HTTP/JSON utilizando
IHttpClientFactory, sin acceder directamente a las bases de datos de
otros servicios.

La solución incorpora autenticación local, autorización por roles,
Google/OpenID Connect, recuperación segura de contraseñas, protección de
endpoints y manejo de fallos entre servicios. La colección Postman
permite demostrar los principales casos de prueba solicitados en la
actividad.

Antes de entregar el proyecto se deben ejecutar las pruebas con los tres
servicios activos y verificar que los secretos, tokens y credenciales
reales no estén publicados en el repositorio.

Autor Erick Sosapanta