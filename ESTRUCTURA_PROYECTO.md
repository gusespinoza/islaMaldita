# Estructura completa del proyecto

## 1. Identificacion general

- Proyecto: **Mi proyecto**
- Motor: **Unity 6000.3.19f1** (`7689f4515d75`)
- Lenguaje: C#
- Rendering: Universal Render Pipeline 17.3.0
- Multijugador: Photon Fusion 2
- Sistema de entrada: Unity Input System 1.19.0
- Tipo: juego cooperativo/social-deduction con construccion, recoleccion y un rol maldito
- Escena principal: `Assets/Scenes/SampleScene.unity`
- Codigo propio: `Assets/_scripts`
- Shaders propios: `Assets/_Shaders`
- Prefabs propios: `Assets/_Prefabs`

## 2. Resumen tecnico

El proyecto usa una arquitectura cliente-servidor autoritativa de Photon Fusion. La autoridad de estado controla fases, roles, temporizadores y consecuencias de gameplay. Los jugadores reciben entrada de red mediante `NetworkInputData`, mientras los RPCs validan permisos en el servidor antes de ejecutar acciones sensibles.

El estado sincronizado se representa principalmente con propiedades `[Networked]`. La simulacion ocurre en `FixedUpdateNetwork()` y la presentacion visual en `Render()` o en metodos `Update()` de componentes no relacionados con Fusion.

### Flujo principal

1. Los jugadores entran a la partida.
2. `RoundManager` espera el minimo configurado de jugadores.
3. Al empezar, se asignan roles aleatorios.
4. Comienza la fase `Harvest`.
5. Los jugadores recolectan madera, liana y fibra.
6. Contribuyen recursos al sitio de construccion.
7. Finaliza la recoleccion y comienza `Voting`.
8. Los jugadores votan por proximidad.
9. `VotingSystem` determina el mas votado.
10. `RoundManager` elimina al jugador expulsado o cambia la partida de fase.
11. La partida puede terminar por barco construido, traidor atrapado o erupcion/tiempo agotado.

## 3. Estructura del repositorio

```text
My project/
|-- Assembly-CSharp-Editor.csproj
|-- Assembly-CSharp.csproj
|-- CLAUDE.md
|-- ESTRUCTURA_PROYECTO.md
|-- Fusion.Menu.Editor.csproj
|-- Fusion.Menu.csproj
|-- Fusion.Unity.Editor.csproj
|-- Fusion.Unity.csproj
|-- InputSystem_Actions.inputactions
|-- Library/
|-- Logs/
|-- My project.slnx
|-- NewAssembly.csproj
|-- Packages/
|-- ProjectSettings/
|-- Unity.Fusion.CodeGen.csproj
|-- UserSettings/
|-- builds/
|   `-- [artefactos de build]
|-- builds.zip
|-- notas_proyecto.md
|-- ithappy.Creative_Characters_FREE.csproj
`-- Assets/
    |-- _scripts/
    |-- _Shaders/
    |-- _Meshes/
    |-- _Prefabs/
    |-- _Recovery/
    |-- Scenes/
    |-- Settings/
    |-- Resources/
    |-- Photon/
    |-- BarzdaFactory/
    |-- MR POLY/
    |-- PurePoly/
    |-- ithappy/
    |-- Veresen/
    |-- msVFX_Free Smoke Effects Pack/
    |-- SimpleOllamaInjection/
    |-- TextMesh Pro/
    |-- TutorialInfo/
    |-- InputSystem_Actions.inputactions
    `-- Readme.asset
```

### Archivos raiz relevantes

- `ProjectSettings/ProjectVersion.txt`: fija Unity 6.3.19f1.
- `Packages/manifest.json`: manifiesto de paquetes de Unity.
- `Packages/packages-lock.json`: versiones resueltas del entorno.
- `*.csproj` y `*.slnx`: archivos generados por Unity para el IDE.
- `Library/`: cache generada por Unity. No debe editarse ni versionarse manualmente.
- `Logs/`: registros de Unity.
- `builds/` y `builds.zip`: artefactos de compilacion, no fuentes.
- `UserSettings/`: preferencias locales del editor.
- `notas_proyecto.md`: notas historicas y pendientes.
- `CLAUDE.md`: instrucciones especificas del proyecto para asistentes de codigo.

## 4. Codigo propio

### 4.1. Convencion de carpetas

```text
Assets/_scripts/
|-- Editor/
|-- Game/
|-- Networking/
|-- Player/
|-- UI/
|-- World/
`-- MiAsistenteUnity.cs
```

### 4.2. Sistema de partida

#### `Assets/_scripts/Game/RoundManager.cs`

Clase principal `RoundManager` derivada de `NetworkBehaviour`.

Responsabilidades:
- Mantener el estado de lobby, partida y resultado.
- Administrar las fases `Harvest`, `Voting` y `Resolution`.
- Asignar aleatoriamente el rol de jugador maldito.
- Contar tiempo de lobby, fase y erupcion.
- Resolver la votacion.
- Eliminar jugadores.
- Disparar victoria por barco, victoria por atrapado o derrota por erupcion.

Estados principales:
- Enum `RoundPhase`: `Harvest`, `Voting`, `Resolution`.
- Enum `MatchState`: `Lobby`, `Playing`, `VictoryBoat`, `VictoryCaught`, `GameOverEruption`.

La clase expone eventos `OnPhaseChanged` y `OnMatchEnded` para desacoplar UI, camara y efectos.

#### `Assets/_scripts/Game/VotingSystem.cs`

Derivado de `NetworkBehaviour`.

Responsabilidades:
- Recibir votos desde los clientes mediante RPC.
- Guardar un voto por `PlayerRef`.
- Devolver el jugador mas votado.
- Reiniciar la votacion entre fases.

Validaciones y actualizaciones de red las realiza la autoridad de estado.

#### `Assets/_scripts/Game/BodyReport.cs`

Implementa un objetivo interactuable asociado a un cuerpo eliminado.

Responsabilidades:
- Permitir que otro jugador informe o encuentre un cuerpo.
- Registrar al reportante en `RoundManager`.
- Exponer el reporte a la UI/HUD.

#### `Assets/_scripts/Game/FogController.cs`

Controla configuraciones de niebla segun el estado visual o de fase.

#### `Assets/_scripts/Game/UIButtonHoverAnimation.cs`

Componente local de UI que anima botones al pasar, presionar y salir el puntero.

### 4.3. Networking y entrada

#### `Assets/_scripts/Networking/NetworkInputData.cs`

Contiene:
- `NetworkInputData`: direccion de movimiento y bits de botones.
- `InputButton`: indices constantes para interactuar, sabotear, votar, correr, saltar y agacharse.
- `ToolType`: `None`, `Axe`, `Machete`, `Hammer`.

Los botones de accion se leen con comparaciones edge-triggered para evitar repeticion por frame.

#### `Assets/_scripts/Networking/InputProvider.cs`

Implementa `INetworkRunnerCallbacks`.

Responsabilidades:
- Capturar movimiento y acciones desde Unity.
- Convertirlos a `NetworkInputData`.
- Entregarlos al runner de Fusion.

Incluye los callbacks necesarios de conexion y ciclo de red.

#### `Assets/_scripts/Networking/PlayerMovement.cs`

Derivado de `NetworkBehaviour`.

Responsabilidades:
- Leer `NetworkInputData`.
- Mover el `CharacterController`.
- Resolver salto, coyote time y agachado/carrera segun configuracion.
- Sincronizar velocidad, velocidad vertical y eventos de salto.
- Separar la simulacion de red de la visualizacion.

### 4.4. Jugador

#### `Assets/_scripts/Player/PlayerInventory.cs`

Enum `MaterialType`: `Wood`, `Liana`, `Fiber`.

Mantiene cantidades sincronizadas:
- `Wood`
- `Liana`
- `Fiber`

Permite sumar, retirar y consultar materiales. Dispara `OnInventoryChanged`.

#### `Assets/_scripts/Player/PlayerHealth.cs`

Derivado de `NetworkBehaviour`.

Mantiene `IsEliminated` como estado sincronizado y ejecuta la eliminacion del jugador. Es utilizado por muerte directa, sabotaje y expulsiones por votacion.

#### `Assets/_scripts/Player/PlayerRole.cs`

Mantiene el estado local/sincronizado del rol maldito.

El servidor asigna el rol mediante RPC dirigido al jugador correspondiente:
- `RPC_AssignRole(bool isTraitor, [RpcTarget] PlayerRef target)`.

#### `Assets/_scripts/Player/PlayerInteract.cs`

Derivado de `NetworkBehaviour`.

Responsabilidades:
- Detectar objetos cercanos con `OverlapSphere`.
- Comprobar que el jugador mire al objetivo.
- Invocar `IInteractable.Interact(...)`.
- Aplicar cooldown de cosecha.
- Sincronizar el evento visual de cosecha.

Solo permite interactuar durante `MatchState.Playing`.

#### `Assets/_scripts/Player/PlayerSabotage.cs`

Acciones reservadas al jugador maldito.

RPCs:
- `RPC_RequestEliminate`: solicita eliminar a un jugador cercano.
- `RPC_RequestSabotageBuild`: solicita reducir progreso de construccion.

Los RPCs vuelven a validar:
- Partida activa.
- Rol maldito.
- Autoridad de entrada.

#### `Assets/_scripts/Player/PlayerVoting.cs`

Detecta jugadores cercanos y permite enviar votos con la entrada `V`.

El voto se procesa por `VotingSystem`.

#### `Assets/_scripts/Player/PlayerTool.cs`

Sincroniza la herramienta equipada.

Tipos compatibles: hacha, machete y martillo.

La herramienta afecta el rendimiento de recoleccion o construccion.

Las variantes `Lolo_Isla`, `Juan_Isla` y `Pepe_Isla` de `Assets/_Prefabs/`
incluyen los visuales en la mano y comparten el controller propio
`Character_Movement_Isla.controller`. Para utilizarlas deben seleccionarse en
la configuracion de avatares del menu o del spawner.

#### `Assets/_scripts/Player/ToolPickup.cs`

Interactuable que permite recoger una herramienta.

#### `Assets/_scripts/Player/CameraFollow.cs`

Controla la camara local y sus modos:
- Seguimiento normal.
- Cinematica.
- Sacudidas menores y mayores.
- Sacudida de explosion final.

### 4.5. Mundo e interactuables

Todos los objetos de mundo que implementan interaccion usan el namespace `FusionDemo`, porque ahi se define o referencia `IInteractable`.

#### `Assets/_scripts/World/ResourceNode.cs`

Representa un nodo cosechable.

Configuracion:
- Tipo de material.
- Cantidad por golpe.
- Golpes necesarios para agotarse.
- Tiempo de reaparicion.
- Opcionalidad de reaparicion.

Mecanica:
- Otorga el material al inventario del jugador.
- Aplica doble produccion segun herramienta compatible.
- Se agota y puede reaparecer con `TickTimer`.

#### `Assets/_scripts/World/BuildSite.cs`

Contiene el progreso de construccion sincronizado.

Clases serializables:
- `MaterialRequirement`.
- `PlaneStage`.
- `MaterialPileVisual`.

Responsabilidades:
- Recibir recursos del jugador.
- Con martillo, aportar hasta dos unidades de progreso por material consumido,
  sin superar el requisito de la etapa.
- Avanzar etapas al completar requisitos.
- Revelar partes visuales segun `CurrentStageIndex`.
- Mostrar montones de materiales.
- Permitir sabotaje.
- Calcular progreso normalizado para la UI.

#### `Assets/_scripts/World/BoatBobbing.cs`

Aplica movimiento de balanceo al barco o entorno acuatico.

#### `Assets/_scripts/World/OceanMeshGenerator.cs`

Genera la malla oceánica en tiempo de edicion o ejecucion.

Incluye editor personalizado `OceanMeshGeneratorEditor`.

#### `Assets/_scripts/World/VolcanoController.cs`

Controla la intensidad visual de la erupcion:
- Particulas de humo.
- Lava.
- Tremores.
- Explosion final.

#### `Assets/_scripts/World/MatchEndSequenceController.cs`

Suscribe a `RoundManager.OnMatchEnded` y reproduce las secuencias finales segun el resultado.

#### `Assets/_scripts/World/EndScreenUI.cs`

Construye y muestra la pantalla final.

Responsabilidades:
- Mostrar resultado.
- Crear tarjetas de jugadores.
- Identificar traidor y eliminados.
- Presentar nombres y roles finales.

#### `Assets/_scripts/World/PlayerResultCard.cs`

Representa una tarjeta de resultado por jugador.

Incluye animacion de aparicion con corrutina.

#### `Assets/_scripts/World/FoliageDisturbanceBroadcaster.cs`

NetworkBehaviour que comunica disturbios de vegetacion a efectos visuales.

#### Feedback visual

- `FiberVisualFeedback.cs`: respuesta visual de fibras.
- `LianaVisualFeedback.cs`: movimiento o cambio visual de lianas.
- `TreeVisualFeedback.cs`: respuesta visual de arboles.

### 4.6. UI

#### `Assets/_scripts/UI/HUDManager.cs`

MonoBehaviour que actualiza periodicamente:
- Estado de lobby.
- Tiempo de cuenta regresiva.
- Fase actual.
- Temporizador.
- Inventario local.
- Rol local.
- Progreso del sitio de construccion.

Usa referencias directas y busquedas `FindFirstObjectByType`.

### 4.7. Asistente local

#### `Assets/_scripts/MiAsistenteUnity.cs`

Componente de asistente mediante Ollama.

Segun la configuracion del proyecto:
- Modelo de chat: `qwen2.5-coder:7b`.
- Modelo de embeddings: `nomic-embed-text`.
- Endpoint: `http://localhost:11434`.
- Frontend RAG: AnythingLLM Desktop.

Nota: esta integracion es una herramienta de desarrollo y no forma parte de la simulacion de Fusion.

### 4.8. Editor

#### `Assets/_scripts/Editor/SnapToTerrainTool.cs`

Herramienta personalizada del editor para alinear objetos al terreno.

## 5. Escena y prefabs

### Escena

- `Assets/Scenes/SampleScene.unity`: unica escena actualmente configurada.

### Prefabs propios

- `Assets/_Prefabs/ToolPickup_Axe.prefab`
- `Assets/_Prefabs/ToolPickup_Hammer.prefab`
- `Assets/_Prefabs/ToolPickup_Machete.prefab`
- `Assets/_Prefabs/bosque_mediano.prefab`
- `Assets/_Prefabs/bosque_pequeño.prefab`
- `Assets/_Prefabs/escenarios/escenario.prefab`
- `Assets/_Prefabs/madera.prefab`
- `Assets/_Prefabs/muerto.prefab`

Los `.meta` asociados contienen identificadores GUID y configuracion de importacion de Unity.

## 6. Recursos graficos y tecnicos

### Shaders propios

`Assets/_Shaders/` contiene:

- `Sh_lava.shadergraph`
- `SH_LavaRock.shadergraph`
- `SH_Ocean..shadergraph`
- `SH_Wind.shadergraph`
- `SH_Wind_NOCOLOR.shadergraph`
- `SH_humo_volcan.shadergraph`
- `SH_movimiento_pasto.shadergraph`
- `SH_smoke_particles.shadergraph`
- `SH_humo.shader`
- Materiales asociados.

La malla generada del oceano esta en `Assets/_Meshes/OceanMesh_Generated.asset`.

### Paquetes visuales vendorizados

Los siguientes directorios contienen activos adquiridos o vendorizados y no deben modificarse como codigo propio:

- `Assets/ithappy`
- `Assets/MR POLY`
- `Assets/PurePoly`
- `Assets/BarzdaFactory`
- `Assets/Veresen`
- `Assets/msVFX_Free Smoke Effects Pack`

El SDK de Photon esta bajo `Assets/Photon` y debe tratarse como referencia o dependencia vendorizada.

## 7. Photon Fusion

### Comportamiento autoritativo

Solo `Object.HasStateAuthority` ejecuta:
- Inicio de partida.
- Cambio de fases.
- Asignacion de roles.
- Resolucion de votacion.
- Temporizadores principales.
- Resultados finales.

### RPCs existentes

- `PlayerRole.RPC_AssignRole`: estado de autoridad hacia un cliente objetivo.
- `VotingSystem.RPC_Vote`: cliente a estado de autoridad.
- `PlayerSabotage.RPC_RequestEliminate`: cliente a estado de autoridad.
- `PlayerSabotage.RPC_RequestSabotageBuild`: cliente a estado de autoridad.
- `RoundManager.RPC_ReportBody`: reporte de cuerpo a la autoridad.

### Convencion de entrada

Las acciones edge-triggered deben comparar `NetworkButtons.WasPressed` contra `_prevInputButtons` dentro de `FixedUpdateNetwork()`.

No deben usar directamente `UnityEngine.Input` dentro de la simulacion de red.

## 8. Inventario y recursos

Materiales definidos:

| Material | Recoleccion | Herramienta de bonus |
|---|---|---|
| Wood | Recurso/nodo de madera | Axe |
| Liana | Recurso/nodo de liana | Machete |
| Fiber | Recurso/nodo de fibra | Machete |

Herramientas:

| Herramienta | Uso |
|---|---|
| Axe | Doble recoleccion de madera |
| Machete | Doble recoleccion de liana y fibra |
| Hammer | Hasta el doble de aporte al construir |

## 9. Paquetes Unity destacados

Dependencias principales del `Packages/manifest.json`:

- Universal Render Pipeline `17.3.0`
- Fusion SDK
- Unity Input System `1.19.0`
- TextMeshPro / UGUI `2.0.0`
- Multiplayer Center `1.0.1`
- AI Navigation `2.0.13`
- Timeline `1.8.12`
- Test Framework `1.6.0`
- Visual Scripting `1.9.11`
- Post Processing `3.5.4`

## 10. Reglas de desarrollo

- Game-specific code belongs under `Assets/_scripts`.
- Keep vendored and purchased assets outside normal code changes.
- Use PascalCase for public classes and methods.
- Use `_camelCase` for serialized/private fields.
- Keep network mutations in state authority.
- Revalidate privileged client requests in server RPC handlers.
- Update networked state through methods or authority.
- Separate simulation (`FixedUpdateNetwork`) from presentation (`Render`/`Update`).
- Use `FindFirstObjectByType<T>()` for scene singletons unless dependency injection is added.
- Add tests in Unity Test Runner when project-authored tests are introduced.

## 11. Construccion y validacion

Este proyecto no tiene un build de C# independiente desde Node o .NET. Unity 6000.3.19f1 es la fuente de verdad.

Validacion recomendada:

1. Abrir el proyecto con Unity 6000.3.19f1.
2. Permitir que Unity importe activos y recompilacion.
3. Revisar errores en la consola.
4. Ejecutar la escena `Assets/Scenes/SampleScene.unity`.
5. Usar Multiplayer Play Mode o varias instancias Fusion para validar red.
6. Usar Window > General > Test Runner si se agregan tests.
7. Para compilacion puntual del IDE, usar los `.csproj`/`.slnx` generados por Unity.

## 12. Estado conocido del proyecto

Segun los scripts y notas existentes:

- El juego tiene lobby, fases, roles, votacion, inventario y construccion.
- El sistema de erupcion y finales tiene controladores dedicados.
- La pantalla final genera tarjetas dinamicas.
- El volcan, humo y efectos ambientales tienen shaders y controladores propios.
- El inventario usa tres recursos: madera, liana y fibra.
- Hay contenido visual low-poly adquirido o agregado por paquetes.
- El asistente local Ollama/AnythingLLM esta pensado para desarrollo.
- El RAG documenta scripts, Markdown, shaders y archivos de texto.

## 13. Pendientes documentados

- Mejorar el humo del volcan.
- Validar el efecto visual final de particulas y color.
- Documentar cada shader propietario.
- Evaluar si la arquitectura actual de inventario y UI debe evolucionar.
- Agregar tests de Unity para red, votos y fases.
- Mantener este documento sincronizado con cambios estructurales.
