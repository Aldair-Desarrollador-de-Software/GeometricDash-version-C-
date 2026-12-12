# ⚡ Pulse Dash

Juego de **ritmo y plataformas** para Windows, inspirado en los clásicos de saltar y esquivar al compás de la música. Controlas un cubo que avanza solo: tu única acción es **saltar** para esquivar picos, aterrizar sobre bloques y llegar al **100 %** del nivel.

Está hecho en **C# con Windows Forms (.NET Framework 4.5)**. No usa librerías externas ni archivos de audio o imágenes: **la música, los efectos de sonido y todos los gráficos se generan por código**.

> 🔞 El juego muestra una pantalla de verificación de edad al iniciar (contenido para mayores de 18 años).

---

## 📸 Captura de pantalla

<p align="center">
  <img src="https://github.com/user-attachments/assets/4881de41-1849-4e00-9ed1-7aa50600e1bf" width="850" alt="Pulse Dash en juego">
</p>

El juego se dibuja en un lienzo de **800 × 450 px**. En pantalla puedes ver:

| Elemento | Qué es |
|----------|--------|
| **Cubo del jugador** | Se mantiene fijo a la izquierda de la pantalla (a 150 px del borde) y **gira en el aire** mientras salta. Deja una estela de partículas al avanzar. |
| **Picos** | Triángulos que están sobre el suelo. Tocarlos significa perder el intento. |
| **Bloques** | Cuadrados y plataformas que puedes **pisar desde arriba**. Si chocas contra ellos de frente, pierdes. |
| **Suelo y fondo** | El fondo se desplaza con efecto de profundidad y combina un color oscuro con un color de acento brillante. |
| **Intento N** | Contador en la esquina superior izquierda con el número del intento actual. |
| **Barra de progreso** | Muestra qué porcentaje del nivel llevas recorrido. |

---

## 🎮 Cómo se juega

1. Al abrir el juego, responde a la pregunta de edad: **S** = tengo 18 años o más, **N** = salir.
2. En el menú, presiona **ESPACIO** para empezar.
3. El cubo avanza automáticamente. **Salta** para esquivar los picos y aterrizar sobre los bloques.
4. Si chocas, el intento termina con un efecto de explosión y sonido; con **ESPACIO** reinicias de inmediato y el contador de intentos aumenta.
5. Si llegas al **100 %**, completas el nivel y la pantalla final te muestra en cuántos intentos lo lograste.

### Controles

| Acción | Tecla |
|--------|-------|
| Saltar | `ESPACIO`, `↑`, `W` o **clic izquierdo** (mantén presionado para saltar sin parar) |
| Pausa | `P` |
| Música ON/OFF | `M` |
| Menú / salir | `ESC` |
| Confirmar edad / salir | `S` / `N` |

> Si cambias de ventana, el juego se **pausa automáticamente**.

### Pantallas del juego

| Pantalla | Descripción |
|----------|-------------|
| **Verificación de edad** | Aviso de contenido para mayores de 18 años. |
| **Menú** | Título, instrucciones de control y tu **mejor progreso** guardado. |
| **Jugando** | El nivel en acción con contador de intentos y barra de avance. |
| **Pausa** | Se muestra `PAUSA`; presiona `P` para continuar. |
| **Derrota** | Efecto de partículas y reinicio rápido. |
| **Victoria** | Mensaje de nivel completado con el número de intentos. |

---

## ✨ Características

- 🎵 **Música generada por código**: un bucle de 8 compases a 120 BPM con progresión *Am – F – C – G*, con bombo, caja, hi-hat, bajo y arpegio. Todo se sintetiza en memoria como un WAV.
- 🔊 **Efecto de sonido** al chocar, también sintetizado.
- 🗺️ **Nivel fijo y aprendible**: se genera con una semilla constante, así que siempre es el mismo y puedes memorizarlo, como en los juegos de ritmo clásicos.
- 📈 **Dificultad progresiva**: al inicio solo aparecen patrones fáciles; poco a poco se desbloquean los 8 patrones y la distancia entre obstáculos se reduce en la segunda mitad.
- 🎨 **Cuatro paletas de color** (cian, rosa, verde menta y naranja) sobre fondos oscuros.
- 💥 **Partículas** en la estela del cubo y en las colisiones.
- 💾 **Mejor progreso guardado** automáticamente.
- ⏱️ **Física con paso fijo de 60 FPS**, para que el salto se sienta igual en cualquier equipo.

---

## 🧱 Patrones del nivel

El nivel se compone de **48 secciones**, cada una elegida entre estos patrones:

| # | Patrón |
|---|--------|
| 0 | Pico simple |
| 1 | Pico doble |
| 2 | Bloque |
| 3 | Pico triple |
| 4 | Bloque y luego un pico |
| 5 | Plataforma larga seguida de pico triple |
| 6 | Escalera: bloque, bloque alto y pico |
| 7 | Pico, espacio y pico doble |

---

## 🧰 Tecnologías

| Tecnología | Uso |
|------------|-----|
| C# | Lenguaje principal |
| Windows Forms | Ventana, entrada de teclado y ratón |
| System.Drawing (GDI+) | Dibujo del juego, partículas y efectos |
| System.Media (`SoundPlayer`) | Reproducción de la música y los sonidos sintetizados |
| .NET Framework 4.5 | Plataforma de ejecución |

---

## 📁 Estructura del proyecto

```
GeometricDash-version-C-/
├── README.md
├── PulseDash.zip               # Copia comprimida del proyecto
└── PulseDash/
    ├── PulseDash.sln           # Solución de Visual Studio
    ├── PulseDash.csproj        # Archivo de proyecto
    ├── LEEME.txt               # Guía rápida en español
    ├── Program.cs              # Punto de entrada
    ├── GameForm.cs             # Pantallas, física, colisiones, dibujo y controles
    ├── LevelBuilder.cs         # Diseño del nivel (patrones de picos y bloques)
    └── AudioSynth.cs           # Música y efectos generados por código
```

---

## ▶️ Cómo ejecutarlo

### Requisitos

- Windows.
- [Visual Studio](https://visualstudio.microsoft.com/) (2012 o superior, incluida la edición Community) con soporte para **.NET Framework 4.5**.

### Pasos

1. Clona el repositorio:
   ```bash
   git clone https://github.com/Aldair-Desarrollador-de-Software/GeometricDash-version-C-.git
   ```
2. Abre `PulseDash/PulseDash.sln` con Visual Studio.
3. Pulsa **F5** para compilar y ejecutar.

También puedes compilar con *Compilar → Compilar solución* y abrir `bin\Debug\PulseDash.exe`.

---

## 💾 Progreso guardado

Tu mejor porcentaje se guarda en:

```
%APPDATA%\PulseDash\best.txt
```

Para reiniciarlo, borra ese archivo.

---

## 🛠️ Personalización

| Qué quieres cambiar | Dónde |
|---------------------|-------|
| Velocidad del juego | `GameForm.cs` → `const float Speed` |
| Altura del salto | `GameForm.cs` → `const float JumpVel` (más negativo = salta más alto) |
| Gravedad | `GameForm.cs` → `const float Grav` |
| Largo del nivel | `LevelBuilder.cs` → `const int count` |
| Colores | `GameForm.cs` → arreglos `bgs` y `accents` |
| Música (acordes) | `AudioSynth.cs` → arreglos `roots` y `chords` |

---

## 🚀 Ideas para mejorar

- Más niveles con distintos temas y música.
- Nuevos obstáculos: portales, plataformas móviles, pads de salto.
- Selector de skins para el cubo.
- Editor de niveles.
- Tabla de mejores puntajes.
- Migrar a un motor de juegos (por ejemplo, MonoGame o Unity).

---

## 📄 Licencia

Proyecto con fines educativos y de entretenimiento. Este proyecto es un homenaje a los juegos de ritmo y plataformas y **no está afiliado a Geometry Dash** ni a sus creadores. Agrega aquí la licencia de tu preferencia (por ejemplo, MIT).
