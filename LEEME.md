# Login Angular + .NET + MySQL

Requisitos: Visual Studio 2022 con ASP.NET y desarrollo web, SDK .NET 8, Node.js 22.12+ (rama 22), XAMPP MySQL en puerto 3306 con root sin contraseña (ajustar appsettings.json si difiere).

1. Inicia MySQL en XAMPP. Apache no es necesario.
2. Abre LoginDemo.sln en Visual Studio. Selecciona Login.Api como proyecto de inicio y perfil Login.Api.
3. Presiona F5 o Ctrl+F5. La compilación instala dependencias Angular si faltan y genera el frontend. El backend crea login_demo, usuarios y admin si no existen.
4. Abre http://localhost:5080 si el navegador no se abre. Usuario admin, clave Admin123.
5. F12 > Application > Local Storage > http://localhost:5080: clave usuario, valor admin.

No es necesario importar SQL, abrir phpMyAdmin ni ejecutar npm start por separado. El SQL original queda como referencia. Si ya existía admin, su contraseña no se modifica.
