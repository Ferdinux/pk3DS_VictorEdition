# Auditoría y Corrección de Bugs en pk3DS (Gen 6 y Gen 7)

Este documento registra la auditoría técnica realizada sobre el código fuente de **pk3DS** (Generación 6: *Pokémon X/Y* y *Rubí Omega/Zafiro Alfa*; Generación 7: *Pokémon Sol/Luna* y *Ultrasol/Ultraluna*), la verificación de cada caso frente al código real y las 3 ROMs de prueba (`Y`, `ZafiroAlfa` y `UltraLuna`), las correcciones aplicadas en el commit `cf232c3` y los resultados de verificación.

---

## 1. Resumen ejecutivo (explicación sencilla)

Se revisaron en profundidad los módulos principales de **pk3DS** (gestión de archivos `ExeFS`, textos en varios idiomas y todos los randomizadores y editores de Gen 6 y Gen 7) para confirmar cuáles errores sospechosos eran **bugs reales** y cuáles eran **falsas alarmas**.

En términos sencillos, se resolvieron cinco grandes problemas que afectaban el uso real de la herramienta:

1. **Compatibilidad con `code.bin` y estabilidad al abrir editores**: Antes, pk3DS fallaba o renombraba archivos a la fuerza si la carpeta `ExtractedExeFS` contenía `code.bin` (sin el punto inicial), y varios editores podían crashear o corromper archivos al cerrarse si algo fallaba al abrirlos. Ahora detecta correctamente tanto `code.bin` como `.code.bin` sin tocar tus archivos sin permiso, cierra las ventanas de forma segura y empaqueta `ExeFS` siempre en el orden correcto.
2. **Textos en español y demás idiomas**: Antes, al randomizar MT/MO o los Pokémon iniciales en Gen 7, las descripciones y diálogos solo se actualizaban en un idioma (o sobreescribían el mismo idioma varias veces por un error interno al cargar los archivos GARC). Ahora se actualizan correctamente en todos los idiomas disponibles de la ROM (8 en Gen 6, 10 en Gen 7).
3. **Opciones de randomizadores que no hacían lo que decían**: Se corrigieron opciones que se ignoraban por completo o aplicaban fórmulas equivocadas, como el multiplicador de nivel de Pokémon salvajes en *X/Y*, los objetos/Megas/tipos temáticos en entrenadores de Gen 7, los legendarios de evento de Gen 5 apareciendo aunque estuvieran desactivados, el archivo `bannedabilities.txt` mal escrito, la pérdida de movimientos al evolucionar (Nivel 0) en Gen 7 y la fórmula de expansión de *learnsets*.
4. **Crashes y errores de índice ("off-by-one")**: Se corrigieron bloqueos al randomizar tiendas (`MartEditor`) y Recogida (`PickupEditor`), un crash seguro al activar clases aleatorias con exclusiones en Gen 7, exclusión del último movimiento y la última Megaevolución disponible, omisión equivocada de movimientos al randomizar (`Combate`/`Maldición`), y el borrado accidental de MO01 (*Corte*) al quitar compatibilidad de MT.
5. **Acumulación de estado y guardado de ajustes**: Se evitó que las listas de evoluciones finales acumularan legendarios/singulares tras cada clic y se mejoró `RandSettings` para guardar/cargar también botones de opción (`RadioButton`) sin crashear ante archivos mal formateados.

Las 3 ROMs base en `RomsBase` (`Y`, `ZafiroAlfa` y `UltraLuna`) **no fueron modificadas en ningún momento**.

---

## 2. Bugs investigados y dictamen por caso

A continuación se detallan las 13 áreas principales auditadas, indicando para cada una su dictamen (**Confirmado — Bug real** o **Falsa alarma**), los archivos afectados, qué ocurría antes y qué hace la corrección actual.

### 1. Detección de `code.bin` / `.code.bin` en ExeFS, renombrado destructivo y cierres inseguros
- **Estado**: **Confirmado (Bug real)**
- **Archivos afectados**:
  - `pk3DS.Core/CTR/ExeFS.cs`
  - `pk3DS.Core/Randomizers/FieldItemRandomizer.cs`
  - `pk3DS.WinForms/Main.cs`
  - `pk3DS.WinForms/Misc/Patch.cs`
  - `pk3DS.WinForms/Subforms/ShinyRate.cs`
  - `pk3DS.WinForms/Subforms/Gen6/ItemEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/MartEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/OPower.cs`
  - `pk3DS.WinForms/Subforms/Gen6/PickupEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TMHMEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TutorEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen7/ItemEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/TMEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/TypeChart7.cs`
- **Qué fallaba antes**:
  - Múltiples editores asumían que `Directory.GetFiles(Main.ExeFSPath)[0]` siempre era `.code.bin`. Sin embargo, cuando una ROM extraída tiene `code.bin` (como `RomsBase\Y` y `RomsBase\UltraLuna`), el orden alfabético coloca `banner.bin` en la posición `[0]` y `code.bin` en `[1]`.
  - `Main.CheckIfExeFS` renombraba destructivamente `code.bin` a `.code.bin` con `File.Move(...)` al abrir la carpeta.
  - En los constructores de los editores ExeFS (`MartEditor6`, `OPower`, `PickupEditor6`, `TMHMEditor6`, `TutorEditor6`, `TMEditor7`, `TypeChart7`, `ShinyRate`), tras mostrar alerta y llamar a `Close()`, **faltaba `return;`**, por lo que el constructor seguía ejecutándose con datos nulos o comprimidos. Además, en los editores que guardan en `Form_Closing` (`OPower`, `TMHMEditor6`, `TutorEditor6`, `TMEditor7`), el cierre temprano intentaba escribir de vuelta sobre `codebin`.
- **Qué hace la corrección**:
  - Se centralizó la búsqueda en `ExeFS.FindCodeBin(string exeFSPath)`, que prioriza `.code.bin` / `code.bin` (sin distinguir mayúsculas) y luego cualquier archivo con `"code"` en el nombre, sin renombrar archivos en disco.
  - Todos los editores, `Main.CheckIfExeFS`, `Main.RebuildExeFS`, `Patch.cs` y `FieldItemRandomizer.cs` usan `ExeFS.FindCodeBin`.
  - Se añadieron los `return;` faltantes tras `Close()` en todos los constructores afectados y guardias en `Form_Closing` (`if (codebin == null || data == null || data.Length % 0x200 != 0) return;`).

### 2. Actualización multi-idioma de descripciones de MT/MO y textos de iniciales (Gen 6 y Gen 7)
- **Estado**: **Confirmado (Bug real)**
- **Archivos afectados**:
  - `pk3DS.Core/Game/GameConfig.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TMHMEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen7/TMEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/StaticEncounterEditor7.cs`
- **Qué fallaba antes**:
  - `TMHMEditor6.SetList()` y `TMEditor7.SetList()` solo actualizaban `TextName.ItemFlavor` del idioma actualmente seleccionado en pk3DS, dejando las descripciones desactualizadas en el resto de idiomas de la ROM (por ejemplo, jugando en español cuando pk3DS estaba en inglés).
  - En `StaticEncounterEditor7.UpdateStarterText()`, el bucle recorría los 10 idiomas de `storytext`, pero reemplazaba usando `specieslist` y `types` del idioma activo en la UI de pk3DS (por ejemplo, buscando `"Rowlet"` en textos en español o japonés, donde nunca coincidía). Además, en USUM no actualizaba las líneas de tipo (`storyText[7 + j]`), y para calcular el tipo anterior usaba `Gifts[j].Form` ya modificado en lugar de la forma original del inicial.
- **Qué hace la corrección**:
  - Se añadió `GameConfig.LanguageCount` (8 en Gen 6, 10 en Gen 7), `GameConfig.GetGameTextIndex(TextName)` y `GameConfig.UpdateTMDescriptionsAllLanguages(ushort[] tmlist, ushort[] hmlist = null)` para actualizar TM01–TM100 (y HM01–HM05 / HM06–HM07 en ORAS) en todos los idiomas presentes en la ROM.
  - `StaticEncounterEditor7.UpdateStarterText` ahora carga `SpeciesNames` y `Types` del `gametext` propio de cada idioma, conserva `oldStarterForms` antes de editar y actualiza también `storyText[7 + j]` en USUM. *(Nota técnica de ROMs Gen 7: los 8 idiomas JP×2, EN, FR, IT, DE, ES y KO actualizan especie y tipo en todas las líneas; en chino simplificado/tradicional —idiomas 8 y 9— `storyText[7 + j]` y `storyText[14 + j]` se actualizan, pero `storyText[1 + j]` usa CJK Unicode estándar mientras Game Freak almacena `gametext[60]` con glifos PUA de fuente 3DS, por lo que el reemplazo literal en `storyText[1 + j]` no aplica en CHS/CHT).*

### 3. Legendarios de evento de Gen 5 añadidos siempre en `SpeciesRandomizer`
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.Core/Randomizers/SpeciesRandomizer.cs`
- **Qué fallaba antes**:
  - En `AddGen5Species`, la línea `if (E) list.Add(494); list.AddRange(Enumerable.Range(647, 3));` carecía de llaves `{ }`. Como resultado, incluso con la opción de legendarios de evento desactivada (`E == false`), Keldeo (647), Meloetta (648) y Genesect (649) siempre se agregaban al pool de especies aleatorias.
- **Qué hace la corrección**:
  - Se encerraron ambas llamadas dentro de `if (E) { list.Add(494); list.AddRange(Enumerable.Range(647, 3)); }`.

### 4. Error tipográfico en `bannedabilites.txt` y lectura insegura en `PersonalRandomizer`
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.Core/Randomizers/PersonalRandomizer.cs`
- **Qué fallaba antes**:
  - El constructor comprobaba `if (File.Exists("bannedabilites.txt"))` (mal escrito, sin la segunda `i`), pero en la línea siguiente intentaba abrir `"bannedabilities.txt"` (bien escrito). Si el usuario creaba `bannedabilities.txt`, el programa lo ignoraba por completo; si existía el archivo mal escrito, lanzaba `FileNotFoundException`. Además, `Convert.ToInt32` lanzaba excepción con líneas vacías o texto no numérico.
- **Qué hace la corrección**:
  - Se unificó el nombre en la constante `const string bannedPath = "bannedabilities.txt";` y se reemplazó `Convert.ToInt32` por `int.TryParse(line.Trim(), out int abilityId)`.

### 5. Off-by-one `MaxMoveID - 1` en `MoveRandomizer`
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.Core/Randomizers/MoveRandomizer.cs`
- **Qué fallaba antes**:
  - `Enumerable.Range(1, MaxMoveID - 1)` generaba el rango `[1 .. MaxMoveID - 1]` (el segundo parámetro de `Enumerable.Range` es la **cantidad**, no el límite superior inclusivo), excluyendo siempre el último movimiento válido de cada juego (por ejemplo, *Luz Aniquiladora* ID 617 en X/Y, *Cerco Dimensión* ID 621 en ORAS o *Estruendo Implacable* ID 728 en USUM).
- **Qué hace la corrección**:
  - Se calcula `var MaxMoveID = Math.Min(config.Info.MaxMoveID, config.Moves.Length - 1);` y se genera `Enumerable.Range(1, MaxMoveID)`.

### 6. Movimientos Nivel 0 en Gen 7 y niveles rotos en `Expand` sin `Spread` en `LearnsetRandomizer`
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.Core/Randomizers/LearnsetRandomizer.cs`
- **Qué fallaba antes**:
  - En Gen 7, los movimientos con nivel `0` representan movimientos aprendidos al evolucionar. Con `Spread = true`, `levels[0] = 1` destruía esos movimientos Nivel 0; `Learn4Level1` sobrescribía desde el índice `0` en vez de después de los movimientos de evolución; y `STABFirst` colocaba el primer movimiento garantizado en el índice `0` en vez de en el primer movimiento de nivel 1.
  - Cuando se activaba `Expand = true` con `Spread = false`:
    - `int lastlevel = Math.Min(1, exist.LastOrDefault());` forzaba `lastlevel` a `<= 1` en lugar de `>= 1`.
    - `levels[i] = Math.Max(100, lastlevel + (exist.Length - i + 1));` tenía invertidos tanto `Math.Max` (debía ser `Math.Min`) como la resta `exist.Length - i + 1` (que daba valores negativos), provocando que **todos** los movimientos expandidos terminaran aprendiéndose al Nivel 100.
    - Si `ExpandTo < exist.Length`, `exist.CopyTo(levels, 0)` lanzaba `ArgumentException`.
- **Qué hace la corrección**:
  - Se cuenta `evoCount` (cantidad inicial de niveles `0` en Gen 7) y se preserva al aplicar `Spread`, `Learn4Level1` y `STABFirst`.
  - En `Spread`, los niveles de subida garantizan `Math.Max(1, (int)(i * increment))`.
  - En `Expand` sin `Spread`, se usa `Array.Copy` con `copyLen = Math.Min(exist.Length, levels.Length)`, `lastlevel = copyLen > 0 ? Math.Max(1, exist[copyLen - 1]) : 0` y `levels[i] = Math.Min(100, lastlevel + (i - copyLen + 1))`.

### 7. `StarterEditor6`: `GetRandomSpecies(i)` pasaba el índice del bucle en vez de la especie
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.WinForms/Subforms/Gen6/StarterEditor6.cs`
- **Qué fallaba antes**:
  - Al randomizar iniciales con opciones de similitud (BST/tipos), se llamaba a `rand.GetRandomSpecies(i)`, pasando `i` (`0`, `1`, `2` — es decir, especie vacía, Bulbasaur o Ivysaur) en lugar de la especie real del inicial que se estaba reemplazando.
- **Qué hace la corrección**:
  - Se corrigió a `rand.GetRandomSpecies(Choices[i][j].SelectedIndex)`.

### 8. `XYWE`: fórmula errónea del multiplicador de nivel de Pokémon salvajes
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.WinForms/Subforms/Gen6/XYWE.cs`
- **Qué fallaba antes**:
  - El control `NUD_LevelAmp` en `XYWE.Designer.cs` tiene un rango de `0.10` a `3.00` (valor por defecto `1.00`, incremento `0.05`): es un multiplicador directo, exactamente igual que en `XYWE.ModifyLevels` y `RSWE.cs`. Sin embargo, `B_Randomize_Click` calculaba `decimal leveldiff = (100 + NUD_LevelAmp.Value) / 100;`. Así, un multiplicador de `1.50` aplicaba `1.015` (+1.5% en vez de +50%), y `0.50` aplicaba `1.005` (subiendo niveles en lugar de reducirlos a la mitad).
- **Qué hace la corrección**:
  - Se cambió a `decimal leveldiff = NUD_LevelAmp.Value;`, consistente con `ModifyLevels` y `RSWE.cs`.

### 9. `SMTE` (Entrenadores Gen 7): checkboxes ignorados y `CHK_TypeTheme` roto
- **Estado**: **Confirmado (Bug real)**
- **Archivo afectado**: `pk3DS.WinForms/Subforms/Gen7/SMTE.cs`
- **Qué fallaba antes**:
  - `CHK_RandomItems` jamás se verificaba: la asignación `pk.Item = items[...]` corría siempre dentro de `if (CHK_RandomPKM.Checked)` aunque `CHK_RandomItems` estuviera desmarcado, y no hacía nada si solo se marcaba `CHK_RandomItems`.
  - `CHK_ReplaceMega` tampoco se verificaba: los entrenadores con Megapiedra (como Dexio o Lysson en USUM) siempre se reemplazaban por otra Mega aunque la opción estuviera desmarcada.
  - `CHK_TypeTheme` elegía `int Type` **dentro** del bucle `foreach (var pk in tr.Pokemon)` (dando un tipo distinto a cada Pokémon del mismo entrenador en vez de un tema por entrenador) y hacía `% 17` en lugar de `% types.Length` (18), excluyendo por completo el tipo Hada (índice 17).
- **Qué hace la corrección**:
  - `Type` se elige una sola vez por entrenador antes del `foreach` usando `% types.Length` (los 18 tipos, incluido Hada).
  - `preserveMegaStone` respeta `CHK_ReplaceMega.Checked`, y `CHK_RandomItems.Checked` se aplica de forma independiente (`if (CHK_RandomItems.Checked && !preserveMegaStone)`).

### 10. `StaticEncounterEditor7`, `FinalEvo` estático y `MegaDictionary.Count - 1`
- **Estado**: **Confirmado (Bug real)**
- **Archivos afectados**:
  - `pk3DS.WinForms/Subforms/Gen7/StaticEncounterEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen6/GiftEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/StaticEncounterEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TrainerRand.cs`
  - `pk3DS.WinForms/Subforms/Gen6/RSTE.cs`
  - `pk3DS.WinForms/Subforms/Gen7/SMTE.cs`
- **Qué fallaba antes**:
  - En `StaticEncounterEditor7`: `(CHK_ReplaceLegend.Checked && ReplaceLegend.Contains(t.Species)) || UnevolvedLegend.Contains(t.Species)` tenía mal la precedencia de operadores, reemplazando Código Cero (772), Cosmog (789) y Poipole (803) por legendarios **incluso con `CHK_ReplaceLegend` desmarcado**.
  - En `StaticEncounterEditor7`: los Pokémon Dominantes (*Totems*) se detectaban comparando `Totem.Contains(t.Species)` por especie en vez de por índice de encuentro, fallando al re-randomizar o coincidiendo con encuentros normales de la misma especie.
  - En 5 editores (`GiftEditor6`, `StaticEncounterEditor6`, `TrainerRand`/`RSTE.rFinalEvo`, `SMTE`, `StaticEncounterEditor7`), `FinalEvo` era un arreglo `static` al que se concatenaban `Legendary` y/o `Mythical` cada vez que se pulsaba Randomizar, duplicando entradas indefinidamente y reteniendo legendarios/singulares aunque luego se desmarcaran las casillas.
  - En 3 editores (`GiftEditor6`, `RSTE`, `SMTE`), `GetRandomMega` usaba `Util.Rand.Next(0, MegaDictionary.Count - 1)`. Como `Random.Next` tiene límite superior **exclusivo**, la última Megaevolución del diccionario nunca podía salir.
- **Qué hace la corrección**:
  - Se corrigió la precedencia a `CHK_ReplaceLegend.Checked && (ReplaceLegend.Contains(t.Species) || UnevolvedLegend.Contains(t.Species))`.
  - Se reemplazó la detección de Totems por índices reales de slot (`TotemSlots_SM` y `TotemSlots_USUM`).
  - `FinalEvo` se reconstruye limpio a partir de `Legal.FinalEvolutions_6` / `Legal.FinalEvolutions_7` en cada randomización.
  - Se corrigió `Util.Rand.Next(0, MegaDictionary.Count)` en los 3 editores.

### 11. `PersonalEditor6/7`, `MartEditor6/7/7UU` y `PickupEditor6/7`: MO01, tutores ORAS y off-by-one en tiendas/Recogida
- **Estado**: **Confirmado (Bug real)**
- **Archivos afectados**:
  - `pk3DS.WinForms/Subforms/Gen6/PersonalEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen7/PersonalEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen6/MartEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/PickupEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MartEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MartEditor7UU.cs`
  - `pk3DS.WinForms/Subforms/Gen7/PickupEditor7.cs`
- **Qué fallaba antes**:
  - En `PersonalEditor6`, al marcar `CHK_NoTutor` (cuyo comentario indicaba preservar compatibilidad de MO), `for (int tm = 0; tm <= 100; tm++)` desmarcaba 101 elementos: las 100 MT (`0..99`) **más MO01 Corte (índice `100`)**.
  - En `PersonalEditor6`, `CHK_AllTutor` activaba `CLB_MoveTutors` pero olvidaba `CLB_ORASTutors`.
  - En `PersonalEditor6` y `PersonalEditor7`, `CHK_NoTutor` desmarcaba elementos iterando `foreach (int ... in CLB.CheckedIndices)` mientras modificaba el mismo `CheckedListBox`.
  - En 8 bucles de randomización de tiendas y Recogida (`MartEditor6`: 1, `PickupEditor6`: 2, `MartEditor7`: 2, `MartEditor7UU`: 2, `PickupEditor7`: 1), la condición `if (ctr <= validItems.Length) continue;` permitía avanzar cuando `ctr == validItems.Length`, provocando `IndexOutOfRangeException` en el siguiente acceso a `validItems[ctr++]`.
- **Qué hace la corrección**:
  - `for (int tm = 0; tm < 100; tm++)` preserva MO01; `CHK_AllTutor` marca también `CLB_ORASTutors`; y los bucles `foreach` sobre `CheckedIndices` se reemplazaron por bucles `for` seguros sobre `Items.Count`.
  - Los 8 bucles de `MartEditor`/`PickupEditor` usan `if (ctr < validItems.Length) continue;`.

### 12. `MoveEditor6` / `MoveEditor7` (`B_Metronome_Click`) y `RandSettings`
- **Estado**:
  - `MoveEditor6` / `MoveEditor7` — `B_Metronome_Click`: **Falsa alarma (NO era bug funcional — solo limpieza)**
  - `RandSettings`: **Confirmado (Bug real)**
- **Archivos afectados**:
  - `pk3DS.WinForms/Subforms/Gen6/MoveEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MoveEditor7.cs`
  - `pk3DS.WinForms/Tools/RandSettings.cs`
- **Análisis de la falsa alarma (`B_Metronome_Click`)**:
  - El código original escribía `if (CB_Move.SelectedIndex is not (117 and 32)) NUD_PP.Value = 0;`, seguido inmediatamente de `if (CB_Move.SelectedIndex == 117) NUD_PP.Value = 40;` y `if (CB_Move.SelectedIndex == 32) NUD_PP.Value = 1;`.
  - Aunque `is not (117 and 32)` era una expresión lógica defectuosa (siempre verdadera porque un índice no puede ser 117 y 32 a la vez), **no causaba ningún fallo real en ejecución** porque los dos `if` posteriores sobrescribían inmediatamente los PP de Metrónomo (índice 117 = ID 118 -> 40 PP) y Placaje (índice 32 = ID 33 -> 1 PP). Se dejó limpio y explícito mediante un `entry switch` con los IDs reales (`118 => 40`, `33 => 1`, `_ => 0`).
  - *(Nota: al revisar este mismo archivo sí se descubrió un bug real adyacente en `B_RandAll_Click` con Struggle/Curse, documentado en la sección 3).*
- **Qué fallaba en `RandSettings.cs` y qué hace la corrección**:
  - `TryGetValue` y `TrySetValue` no soportaban `RadioButton`, perdiendo su estado al guardar/cargar ajustes.
  - `Load` fallaba si había líneas en blanco iniciales/consecutivas, si faltaba una línea en blanco al final (`Array.FindIndex` devolvía `-1`) o si había nombres de formulario duplicados (`Settings.Add` lanzaba excepción).
  - Al restaurar valores, `NumericUpDown` podía lanzar `ArgumentOutOfRangeException` y `ComboBox` podía recibir índices fuera de rango.
  - Ahora soporta `RadioButton`, ignora líneas vacías, maneja el final de archivo (`if (end < 0) end = lines.Length`), usa `Settings[formname] = list`, aplica `Math.Clamp` a `NumericUpDown` y valida `c >= -1 && c < cb.Items.Count` en `ComboBox`.

### 13. `StaticEncounterEditor7`: `CHK_RandomAbility` en `Gifts`/`Trades` vs `Encounters`
- **Estado**: **Falsa alarma (NO era bug — se dejó intacto)**
- **Archivos revisados**:
  - `pk3DS.Core/Structures/Gen7/EncounterGift7.cs`
  - `pk3DS.Core/Structures/Gen7/EncounterTrade7.cs`
  - `pk3DS.Core/Structures/Gen7/EncounterStatic7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/StaticEncounterEditor7.cs`
- **Análisis de la falsa alarma**:
  - A primera vista parecía una inconsistencia que `StaticEncounterEditor7` asignara `Util.Rand.Next(0, 3)` (valores `{0, 1, 2}`) en `Gifts` y `Trades`, mientras que en `Encounters` asigna `Util.Rand.Next(1, 4)` (valores `{1, 2, 3}`).
  - Sin embargo, la diferencia es **intencional y correcta**, porque los formatos binarios de Gen 7 codifican la habilidad con bases distintas (confirmado tanto en las estructuras de `pk3DS.Core` como en el GARC `a/1/5/9` de `RomsBase\UltraLuna`):
    - **`EncounterGift7`** (`Data[0x6]`, `sbyte`): `-1` = aleatoria (*Any 1 or 2*), `0` = Habilidad 1, `1` = Habilidad 2, `2` = Habilidad Oculta (en la UI `CB_GAbility` suma/resta `1`, y `GetSummary()` calcula `1 << Ability`).
    - **`EncounterTrade7`** (`Data[0xC]`, `byte`/`int`): misma base `0` (`0` = Habilidad 1, `1` = Habilidad 2, `2` = Habilidad Oculta; `CB_TAbility` también suma/resta `1`, y los 7 intercambios de *Ultra Luna* usan `0` y `1`).
    - **`EncounterStatic7`** (campo de 3 bits `(Data[0x6] & 0x70) >> 4`): `0` = aleatoria (*Any 1 or 2*), `1` = Habilidad 1, `2` = Habilidad 2, `3` = Habilidad Oculta (`CB_EAbility` mapea directamente `entry.Ability`, y `GetSummary()` calcula `1 << (Ability - 1)`).
  - En los tres casos el randomizador selecciona correctamente entre Habilidad 1, Habilidad 2 o Habilidad Oculta, por lo que no se modificó el código.

---

## 3. Bugs adicionales ("bonus") descubiertos y corregidos

Durante la verificación contra las ROMs reales y la revisión de código previa al commit, se detectaron y corrigieron los siguientes bugs adicionales que no formaban parte de la lista inicial:

1. **`GameConfig.GetGARCByReference` ignoraba `gr.Reference`** (`pk3DS.Core/Game/GameConfig.cs`)
   - **Problema**: El método llamaba a `GetMemGARC(gr.Name)` y `GetGARCPath(gr.Name)` ignorando por completo la ruta relativa específica `gr.Reference` calculada por `GetRelativeGARC(lang, ...)`. Como consecuencia, cualquier código multi-idioma (incluido `StaticEncounterEditor7.UpdateStarterText`) leía y sobreescribía 10 veces el archivo del idioma activo en vez de los otros idiomas de la ROM.
   - **Solución**: Ahora construye `string path = Path.Combine(RomFS, gr.Reference);` y abre directamente ese archivo (`new GARC.MemGARC(File.ReadAllBytes(path))`).

2. **Orden canónico de empaquetado de ExeFS (`.code` siempre en slot 0)** (`pk3DS.Core/CTR/ExeFS.cs`)
   - **Problema**: Al dejar de renombrar `code.bin` a `.code.bin` en disco, `ExeFS.PackExeFS` y `ExeFS.SetData` escribían el nombre `"code"` (sin el punto) y ordenaban según el orden recibido (`banner`, `code`, `icon`), dejando `.code` fuera del slot 0 requerido por el formato ExeFS de 3DS.
   - **Solución**: Se añadió `GetExeFSEntryName` (que normaliza `"code"` a `".code"`) y se ordenan las entradas con `files.OrderBy(GetExeFSEntryName, StringComparer.Ordinal).ToArray()` tanto en `PackExeFS` como en `SetData`, garantizando que `".code"` ocupe siempre el slot 0.

3. **Guardia `Main.ShowIfOpen` contra `ObjectDisposedException`** (`pk3DS.WinForms/Main.cs`)
   - **Problema**: Al corregir los constructores de los editores ExeFS/CRO para que llamaran a `Close(); return;` ante errores (por ejemplo, `.code.bin` comprimido o faltante), llamar inmediatamente después a `.Show()` o `.ShowDialog()` en `Main.cs` sobre un formulario ya cerrado/desechado lanzaba `ObjectDisposedException`.
   - **Solución**: Se añadió el helper `Main.ShowIfOpen(Form form, bool dialog = false)` que verifica `if (form.IsDisposed) return;` antes de mostrar la ventana, aplicado en los botones de `Pickup`, `TMHM`, `Mart`, `MoveTutor`, `OPower`, `ShinyRate` y `TypeChart`.

4. **`SMTE`: `CHK_ForceFullyEvolved` sobrescribía Megas y rompía `CHK_TypeTheme`** (`pk3DS.WinForms/Subforms/Gen7/SMTE.cs`)
   - **Problema**: Si el usuario activaba `CHK_ForceFullyEvolved` junto con `CHK_ReplaceMega` sin incluir legendarios/singulares (`CHK_L`/`CHK_E` desmarcados), las especies Mega del diccionario que no pertenecen a `Legal.FinalEvolutions_7` (**Mewtwo #150**, **Latias #380**, **Latios #381** y **Diancie #719**) fallaban `!finalEvo.Contains(pk.Species)` y eran sobrescritas por otra especie sin relación con la Megapiedra equipada; además, si estaba activo `CHK_TypeTheme`, la sustitución por evolución final ignoraba el tipo temático del entrenador.
   - **Solución**: Se protegió la condición con `!preserveMegaStone` y, cuando `Type != -1`, se filtra `finalEvo` por el tipo temático (`evoPool`), recurriendo a `finalEvo` completo solo si el filtro quedara vacío.

5. **`SMTE`: crash por `SpecialClasses == null` y campos `static` obsoletos al cambiar entre SM y USUM** (`pk3DS.WinForms/Subforms/Gen7/SMTE.cs`, `pk3DS.WinForms/Subforms/Gen7/StaticEncounterEditor7.cs`)
   - **Problema**: En `SMTE`, `private static int[] SpecialClasses;` solo se inicializaba en el constructor si `CHK_RandomClass.Checked` era `true` antes de cargar `RandSettings` (siempre `false` por diseño). Al activar `CHK_RandomClass` + `CHK_IgnoreSpecialClass` en la interfaz y pulsar Randomizar, `SpecialClasses.Contains(...)` lanzaba `ArgumentNullException`. Además, `ImportantTrainers`, `Legendary`, `Mythical`, `MegaDictionary` y `ReplaceLegend` eran `static`, conservando tablas de SM si luego se abría USUM (o viceversa) sin reiniciar pk3DS.
   - **Solución**: Se convirtieron a campos de instancia `readonly` inicializados siempre según `Main.Config.USUM`.

6. **`MoveEditor6` y `MoveEditor7`: off-by-one al omitir Combate (`Struggle`) y Maldición (`Curse`)** (`pk3DS.WinForms/Subforms/Gen6/MoveEditor6.cs`, `pk3DS.WinForms/Subforms/Gen7/MoveEditor7.cs`)
   - **Problema**: `CB_Move` elimina el movimiento `0` (`---`), de modo que el índice `i` del ComboBox está desplazado en `-1` respecto al ID real `entry`. En `B_RandAll_Click`, `if (i is 165 or 174) continue;` omitía Esquema (166) y Azote (175), mientras **sí randomizaba** Combate (165) y Maldición (174).
   - **Solución**: Se corrigió a `if (entry is 165 or 174) continue;`.

7. **Simetría de `RemapCharacters` al leer y escribir textos de MT/MO** (`pk3DS.Core/Game/GameConfig.cs`)
   - **Problema**: Al actualizar textos en múltiples idiomas, leer sin el mismo flag `RemapCharacters` con el que se vuelve a codificar puede alterar símbolos especiales (como `♂`/`♀` o caracteres remapeados).
   - **Solución**: `UpdateTMDescriptionsAllLanguages` pasa `RemapCharacters` de forma simétrica tanto en `new TextFile(this, ..., RemapCharacters)` como en `TextFile.GetBytes(this, ..., RemapCharacters)`.

8. **Otros detalles de robustez corregidos en la revisión**:
   - `TypeChart7`: se movió `InitializeComponent()` al inicio del constructor antes de los posibles `Close(); return;`.
   - `StaticEncounterEditor7`: se añadió `oldStarterForms` para consultar el tipo original del inicial con su forma original, y en USUM se actualiza también `storyText[7 + j]` (texto del tipo de inicial).
   - `FieldItemRandomizer`: delega `FindCodeBin` directamente a `CTR.ExeFS.FindCodeBin` para evitar duplicación.

---

## 4. Resumen de verificación

- **Compilación Release (`dotnet build pk3DS.slnx -c Release`)**:
  - **0 errores** (16 advertencias `CA2022` preexistentes en archivos antiguos no modificados; **0 advertencias** en los 35 archivos modificados).
- **Batería de verificación automatizada**:
  - **56/56 aserciones aprobadas** validando los algoritmos corregidos, la integridad binaria de ExeFS/GARC/textos multi-idioma y los flujos de randomización contra las 3 ROMs reales:
    - `RomsBase\Y` (Gen 6 — *Pokémon Y*, con `code.bin`)
    - `RomsBase\ZafiroAlfa` (Gen 6 — *Pokémon Zafiro Alfa*, con `.code.bin`)
    - `RomsBase\UltraLuna` (Gen 7 — *Pokémon Ultra Luna*, con `code.bin`)
- **Integridad de `RomsBase`**:
  - Confirmado intacto: **0 archivos modificados** dentro de `RomsBase` (los 2.064 archivos conservan sus marcas de tiempo originales del `1/12/2026`).

---

## 5. Inventario de archivos modificados

### Código fuente — commit `cf232c3` (35 archivos)

- **pk3DS.Core (7 archivos)**:
  - `pk3DS.Core/CTR/ExeFS.cs`
  - `pk3DS.Core/Game/GameConfig.cs`
  - `pk3DS.Core/Randomizers/FieldItemRandomizer.cs`
  - `pk3DS.Core/Randomizers/LearnsetRandomizer.cs`
  - `pk3DS.Core/Randomizers/MoveRandomizer.cs`
  - `pk3DS.Core/Randomizers/PersonalRandomizer.cs`
  - `pk3DS.Core/Randomizers/SpeciesRandomizer.cs`
- **pk3DS.WinForms — General / Herramientas (4 archivos)**:
  - `pk3DS.WinForms/Main.cs`
  - `pk3DS.WinForms/Misc/Patch.cs`
  - `pk3DS.WinForms/Subforms/ShinyRate.cs`
  - `pk3DS.WinForms/Tools/RandSettings.cs`
- **pk3DS.WinForms — Gen 6 (14 archivos)**:
  - `pk3DS.WinForms/Subforms/Gen6/GiftEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/ItemEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/MartEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/MoveEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/OPower.cs`
  - `pk3DS.WinForms/Subforms/Gen6/PersonalEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/PickupEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/RSTE.cs`
  - `pk3DS.WinForms/Subforms/Gen6/StarterEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/StaticEncounterEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TMHMEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TrainerRand.cs`
  - `pk3DS.WinForms/Subforms/Gen6/TutorEditor6.cs`
  - `pk3DS.WinForms/Subforms/Gen6/XYWE.cs`
- **pk3DS.WinForms — Gen 7 (10 archivos)**:
  - `pk3DS.WinForms/Subforms/Gen7/ItemEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MartEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MartEditor7UU.cs`
  - `pk3DS.WinForms/Subforms/Gen7/MoveEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/PersonalEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/PickupEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/SMTE.cs`
  - `pk3DS.WinForms/Subforms/Gen7/StaticEncounterEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/TMEditor7.cs`
  - `pk3DS.WinForms/Subforms/Gen7/TypeChart7.cs`

### Documentación — commit de documentación (1 archivo)
- `BUGFIXES.md` (este archivo)
