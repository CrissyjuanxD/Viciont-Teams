# Viciont Tems

**[Descargar Viciont Tems.exe para Windows x64 (21,5 KiB)](https://raw.githubusercontent.com/CrissyjuanxD/Viciont-Teams/main/Viciont%20Tems.exe)**

SHA-256 · `8b43f3efe1ec45127aa43ffb940473aeff8e195a8438f8f58d215c1b9a99f6e9`

Utilidad en español para bloquear atajos de reuniones de Microsoft Teams en Windows 10 y 11 x64. Ejecuta **Viciont Tems.exe**. No requiere instalación. Usa Windows Forms y .NET Framework 4.6 o posterior, incluido en estas versiones de Windows.

**El bloqueo es global.** También se aplica al juego y al resto de aplicaciones, incluso si Teams está cerrado. Si usas Ctrl para agacharte y Espacio para saltar, al pulsarlos juntos el juego podría perder el salto. Puedes desmarcar esa combinación o cambiar los controles del juego.

## Uso

1. Comprueba que la ventana indica **Protección activa**. Al abrir por primera vez se bloquean estas cinco combinaciones.

   | Atajo | Función habitual |
   |---|---|
   | Ctrl + Shift + M | Micrófono |
   | Ctrl + Espacio | Activar temporalmente el micrófono |
   | Windows + Alt + K | Control del micrófono desde Windows en aplicaciones compatibles |
   | Ctrl + Shift + O | Cámara |
   | Ctrl + Shift + H | Colgar |

2. Marca los demás atajos que quieras bloquear. **Marcar todos** y **Desmarcar todos** cambian la selección. Ten en cuenta que entre los 30 atajos figura Ctrl + S, usado para guardar en muchas aplicaciones.
3. Usa **Pausar protección** para desbloquear los atajos sin perder tu selección. **Activar protección** vuelve a aplicarla. Si no hay casillas marcadas, **Bloquear todos** selecciona y activa la lista completa.
4. Minimiza la ventana para continuar en la bandeja del sistema. Haz doble clic en el icono para volver o pulsa el botón derecho para pausar, reanudar o salir. La X de la ventana cierra la aplicación y retira el filtro.

Cada cambio se guarda en `%LOCALAPPDATA%\Viciont Tems\ajustes.ini` para el usuario de Windows. La pausa también se conserva al reiniciar. Para recuperar la selección inicial, cierra el programa y elimina ese archivo.

## Alcance y privacidad

- El filtro global de Win32 (`WH_KEYBOARD_LL`) funciona en el escritorio de la sesión y no necesita que Teams tenga el foco. No controla el estado del micrófono ni de la cámara. Comprueba ambos en Teams antes de jugar.
- Se compara el conjunto exacto de Ctrl, Shift, Alt y Windows al pulsar la tecla final. Se admiten los dos lados del teclado. Las demás letras que tengas pulsadas para moverte en el juego no cuentan como modificadores. Ctrl + Shift + Espacio tiene su propia casilla y no coincide con Ctrl + Espacio.
- Los modificadores siempre se dejan pasar. Cuando se suprime la pulsación inicial también se suprimen sus repeticiones y su liberación. No se generan pulsaciones artificiales. No se registra lo que escribes, no se envían datos y no se accede a los procesos de Teams ni del juego.
- El catálogo sigue la sección de llamadas y reuniones para Windows de la [guía de Microsoft](https://support.microsoft.com/en-us/office/keyboard-shortcuts-for-microsoft-teams-2e8e2a70-e8d8-4a19-949b-4c36dd5292d2). Se excluye F11 porque es una tecla individual. Las teclas más y menos corresponden a VK_OEM_PLUS y VK_OEM_MINUS. Pueden variar según el teclado y no incluyen el teclado numérico. Los atajos personalizados en Teams no se detectan automáticamente.
- Windows puede reservar algunas combinaciones, especialmente Windows + Alt + K. También pueden influir los permisos, la entrada directa de un juego, otros filtros y los sistemas antitrampas. La aplicación no intenta evadir restricciones. Windows puede retirar un hook sin avisar si el proceso no responde. El estado indica si se pudo instalar, sin comprobar cada evento.
- El ejecutable no tiene firma digital. Windows puede mostrar una advertencia de SmartScreen.

## Compilar y probar

Desde la raíz del proyecto con el SDK de .NET 8 y acceso a NuGet para restaurar las referencias de compilación, ejecuta estos comandos.

```powershell
dotnet build ViciontTems.csproj -c Release
dotnet run --project tests/Tests.csproj -c Release
```

El archivo de distribución es `bin\Release\net46\Viciont Tems.exe`. El SDK se necesita para compilar y ejecutar las pruebas. El programa usa únicamente ensamblados de .NET Framework y funciones de Windows.

Las pruebas automatizadas verifican la selección, las combinaciones exactas, las repeticiones, la liberación de teclas y la persistencia. Para verificar el funcionamiento real en Windows, usa una reunión de prueba sin otras personas y sigue esta lista.

- Con la protección en pausa, comprueba primero qué atajos reconoce tu versión de Teams con y sin foco. Un atajo que ya no funciona en segundo plano no sirve para confirmar el bloqueo.
- Activa la protección y verifica los mismos atajos con Teams en primer plano, después minimizado y con Viciont Tems en la bandeja.
- Mantén Ctrl + Espacio, suelta primero Ctrl y luego Espacio. Comprueba que puedes escribir espacios y letras normalmente. Repite con Ctrl y Shift del lado derecho y con una combinación desmarcada.
- Cambia una casilla y reinicia la aplicación. Comprueba que conserva la selección. Usa **Salir** desde la bandeja y comprueba que los atajos vuelven a funcionar.
