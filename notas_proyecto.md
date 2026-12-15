# Notas del proyecto — Mi Juego

## Información general
- Motor: Unity
- Lenguaje: C#
- Render Pipeline: URP (Universal Render Pipeline)
- Estilo visual: low-poly estilizado
- Estado: proyecto a medias, en desarrollo activo

## Asistente IA local
- Motor de inferencia: Ollama
- Modelo de chat: `qwen2.5-coder:7b`
- Modelo de embeddings: `nomic-embed-text`
- Frontend para RAG: AnythingLLM Desktop
- Workspace de AnythingLLM: `mi-espacio-de-trabajo`
- URL de Ollama: `http://localhost:11434`
- Configuración de GPU: Vulkan habilitado (`OLLAMA_VULKAN=1`, `OLLAMA_IGPU_ENABLE=1`)
- Hardware: AMD Ryzen 7 7730U + Radeon integrada, 16 GB RAM

### Script de subida al RAG
- Archivo: `subir_scripts.py`
- Ubicación: `C:/proyectos/`
- Carpetas que indexa actualmente:
  - `C:/proyectos/My project/Assets/_scripts`
  - `C:/proyectos/My project/Assets/_Shaders`
- Extensiones: `.cs`, `.md`, `.txt`, `.shader`, `.compute`
- Carpetas excluidas: `Library`, `Temp`, `Obj`, `Build`, `Builds`, `Logs`, `Packages`, `UserSettings`, `node_modules`, `.git`, `.vs`, `.idea`, `bin`, `obj`
- Envío en lotes de 50 documentos
- Registro incremental en `registro_subidas.json` (solo sube archivos modificados)
- Modo diagnóstico: `python subir_scripts.py --diagnostico`

## Sistemas implementados (según scripts)
- `HUDManager`: gestión de la UI del juego (estados, tiempo, inventario, progreso)
- `RoundManager`: estado del juego, fases, tiempo restante
- `PlayerInventory`: recursos (madera, liana, fibras)
- `PlayerRole`: roles cooperativo / maldito
- `InventorySlot`: iconos y cantidades en el inventario
- `FusionDemo.BuildSite`: progreso de construcción
- `EndScreenUI`: pantalla final
- Juego cooperativo con fases de sala de espera, construcción y victoria/derrota

## Shaders
### `Sh_lava` (lava del volcán)
Ruta: `Assets/_Shaders/Sh_lava.shadergraph`
Material: `Mat_LavaRock`
Aplicado a: `Plane_002` (dentro del volcán)

**Receta final que funciona:**
- `Position` (Space = **Object**) → `Split` → usar **X** e **Y**
- `Vector 2` con (X, Y) → UV del `Tiling And Offset`
- `Tiling And Offset`:
  - Tiling = **(2, 2)**
  - Offset = `Time × 0.25` (positivo = sube, negativo = baja)
- `Simple Noise` (Scale = 5) → `Remap` con In Min Max = **(0.3, 0.7)**, Out Min Max = (0, 1)
- `Remap` → input **Time** del `Sample Gradient`
- `Gradient` con 5 colores: negro → rojo → naranja → amarillo → blanco
- `Sample Gradient` → **Base Color**
- `Fresnel` (Power = **1.5**) × `Sample Gradient` → **Emission**
- Metallic = 0.15, Smoothness = 0.15

**Aprendizajes clave:**
- NO añadir `Time` directamente a la gradiente (aplasta el contraste espacial y se ve gris).
- Usar Object Space + Split(X,Y) en lugar de World Position completo (evita que las caras del mesh se vean estiradas de forma distinta).
- El flujo debe venir del desplazamiento del ruido, no de la oscilación global del color.
- La dirección del flujo se controla con el signo del Multiply que va al Offset.
- Para invertir arriba/abajo: cambiar el signo de la componente Y del Vector2 del offset.

## Sistema de partículas
### Humo del volcán
Estado: pendiente de mejora
Objetivo:
- Aspecto "pomposo" y caricaturesco
- Color ceniza real (grises neutros, sin dominantes)
- Menos partículas pero más grandes y con más volumen
- Curvas de Size y Alpha con easing agresivo
- Noise con fuerza alta para efecto "algodón"

Pendiente:
- Revisar configuración actual (Main, Emission, Shape, Color over Lifetime, Size over Lifetime, Velocity, Noise, Renderer)
- Definir si el humo sale del cráter o de otra zona
- Confirmar tipo de cámara (primera/tercera/isométrica/fija)
- Confirmar si se usará shader propio o el Particle/Standard

## Convenciones y decisiones
- Nombres de scripts en PascalCase (`HUDManager`, `PlayerInventory`)
- Prefijo `_scripts` para la carpeta principal de código
- Prefijo `_Shaders` para la carpeta de shaders
- Nombres de shaders: `Sh_<nombre>` (por ejemplo `Sh_lava`, `Sh_movimiento_pasto`, `Sh_Wind`)

## Herramientas en uso
- Unity (versión del proyecto)
- Ollama + qwen2.5-coder:7b (asistente local)
- AnythingLLM (RAG sobre el proyecto)
- Shader Graph (para shaders visuales)

## Sesiones de trabajo con el asistente
Cuando abras una nueva sesión con el asistente, comparte este archivo primero.
Luego describe:
1. En qué sistema estás trabajando.
2. Qué estado tiene actualmente.
3. Qué quieres conseguir.
4. Si hace falta, adjunta capturas o el archivo en cuestión.

## Pendientes / ideas
- Mejorar el humo del volcán (pomposo, ceniza real)
- Documentar otros shaders (`Sh_movimiento_pasto`, `Sh_Wind`)
- Revisar sistemas de gameplay si hace falta (inventario, roles, construcción)