using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using pk3DS.Core.CTR;
using pk3DS.Core.Randomizers;
using pk3DS.Core.Structures;

namespace pk3DS.Core.Tools;

public sealed class SpoilerExportOptions
{
    public bool WriteUserSpoilerTxt { get; set; } = true;
    public bool WriteDevAuditJson { get; set; } = true;

    public bool IncludeStarters { get; set; } = true;
    public bool IncludeTMsHMs { get; set; } = true;
    public bool IncludeMoveTutors { get; set; } = true;
    public bool IncludeTrades { get; set; } = true;
    public bool IncludeFieldItems { get; set; } = true;
    public bool IncludeMarts { get; set; } = true;
    public bool IncludeStaticGifts { get; set; } = true;
    public bool IncludeWildEncounters { get; set; } = true;
    public bool IncludeTrainers { get; set; } = true;
    public bool KeyTrainersOnly { get; set; }
    public bool IncludeSpeciesAndMoves { get; set; }
}

public sealed record AuditDiagnostic(string Severity, string Category, string Target, string Message);

public sealed record AuditExportResult(
    string UserSpoilerTxtPath,
    string DevAuditJsonPath,
    int ErrorCount,
    int WarningCount);

public static class RomAuditExporter
{
    private static readonly byte[] Gen6TmSig = [0xD4, 0x00, 0xAE, 0x02, 0xAF, 0x02, 0xB0, 0x02];
    private static readonly byte[] Gen7TmSig = [0x03, 0x40, 0x03, 0x41, 0x03, 0x42, 0x03, 0x43, 0x03];

    private static readonly byte[] Gen6MartSig =
        [0x00, 0x72, 0x6F, 0x6D, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D, 0x65, 0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00];
    private static readonly byte[] Gen6MartPatchedSig =
        [0x00, 0x72, 0x6F, 0x6D, 0x32, 0x3A, 0x2F, 0x44, 0x6C, 0x6C, 0x53, 0x74, 0x61, 0x72, 0x74, 0x4D, 0x65, 0x6E, 0x75, 0x2E, 0x63, 0x72, 0x6F, 0x00, 0xFF];
    private static readonly byte[] SmMartSig =
    [
        0x2D, 0x00, 0x00, 0x00, 0x3B, 0x00, 0x00, 0x00, 0x2F, 0x00, 0x00, 0x00, 0x3D, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x00,
        0x10, 0x00, 0x00, 0x00, 0x0E, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00,
    ];

    public static AuditExportResult Export(
        GameConfig config,
        string romFSPath,
        string exeFSPath,
        string outputDirectory,
        SpoilerExportOptions options,
        string backupDirectory = null,
        RomFileSnapshot sessionSnapshot = null,
        string cleanBaseRomDir = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        options ??= new SpoilerExportOptions();
        if (string.IsNullOrWhiteSpace(outputDirectory))
            throw new ArgumentException("Output directory cannot be empty.", nameof(outputDirectory));
        Directory.CreateDirectory(outputDirectory);

        var speciesNames = config.GetText(TextName.SpeciesNames);
        var moveNames = config.GetText(TextName.MoveNames);
        var itemNames = config.GetText(TextName.ItemNames);
        var abilityNames = config.GetText(TextName.AbilityNames);
        var typeNames = config.GetText(TextName.Types);
        var trainerNames = config.GetText(TextName.TrainerNames);
        var trainerClasses = config.GetText(TextName.TrainerClasses);
        var natures = config.GetText(TextName.Natures);

        string NameOf(string[] table, int id, string empty = "---")
            => id >= 0 && table != null && id < table.Length ? table[id] : $"{empty} (#{id})";

        var diagnostics = new List<AuditDiagnostic>();

        // 1. Modified files & binary patches
        List<ModifiedRomFile> modifiedFiles = [];
        try
        {
            modifiedFiles = LayeredFsExporter.FindModifiedFiles(config, romFSPath, exeFSPath, sessionSnapshot, cleanBaseRomDir);
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "ExportDiff", "ModifiedFiles", $"Could not diff modified files: {ex.Message}"));
        }

        List<BinaryPatchStatus> binaryPatches = [];
        try
        {
            var pm = new BinaryPatchManager(config, romFSPath, exeFSPath, backupDirectory ?? Path.GetTempPath());
            binaryPatches = pm.GetStatuses();
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "BinaryPatches", "PatchManager", $"Could not read binary patch statuses: {ex.Message}"));
        }

        // 2. Starters & rival handler
        RivalStarterHandler rivalHandler = null;
        try
        {
            rivalHandler = new RivalStarterHandler(config, romFSPath);
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("ERROR", "Starters", "RivalStarterHandler", $"Failed reading starters: {ex.Message}"));
        }

        var starterEntries = new List<StarterAuditEntry>();
        if (rivalHandler != null)
        {
            for (int i = 0; i < 3; i++)
            {
                var st = rivalHandler.Starters[i];
                var chain = rivalHandler.GetStarterChain(i)
                    .Select(stage => new StarterStageAudit(
                        stage.Species,
                        NameOf(speciesNames, stage.Species),
                        stage.Form,
                        stage.MinLevel))
                    .ToList();
                starterEntries.Add(new StarterAuditEntry(
                    i + 1,
                    st.Species,
                    NameOf(speciesNames, st.Species),
                    st.Form,
                    chain));
            }
        }

        // 3. TMs / HMs
        var tmList = new List<TmDataEntry>();
        var hmList = new List<TmDataEntry>();
        ReadTMsHMs(config, exeFSPath, moveNames, typeNames, tmList, hmList, diagnostics);

        // 4. Move Tutors
        var tutorEntries = new List<TutorAuditEntry>();
        ReadMoveTutors(config, romFSPath, exeFSPath, moveNames, typeNames, tutorEntries, diagnostics);

        // 5. In-Game Trades
        var tradeEntries = new List<TradeAuditEntry>();
        ReadTrades(config, exeFSPath, speciesNames, itemNames, abilityNames, natures, tradeEntries, diagnostics);

        // 6. Field Items
        var fieldItems = new List<FieldItemAuditEntry>();
        ReadFieldItems(config, exeFSPath, itemNames, fieldItems, diagnostics);

        // 7. Poké Marts
        var itemPrices = ReadItemPrices(config);
        var marts = new List<MartAuditEntry>();
        ReadMarts(config, romFSPath, exeFSPath, itemNames, itemPrices, marts, diagnostics);

        // 8. Static & Gifts
        var giftsAndStatic = new List<StaticGiftAuditEntry>();
        ReadStaticAndGifts(config, romFSPath, speciesNames, itemNames, giftsAndStatic, diagnostics);

        // 9. Wild Encounters
        var wildAreas = new List<WildAreaAuditEntry>();
        ReadWildEncounters(config, speciesNames, wildAreas, diagnostics);

        // 10. Trainers
        var trainers = new List<TrainerAuditEntry>();
        ReadTrainers(config, rivalHandler, speciesNames, moveNames, itemNames, abilityNames, trainerNames, trainerClasses, trainers, diagnostics);

        // 11. Species & Moves + Evolution diagnostics
        var speciesList = ReadSpeciesAndAudit(config, speciesNames, typeNames, abilityNames, diagnostics);
        var moveList = ReadMoves(config, moveNames, typeNames);

        int errorCount = diagnostics.Count(d => d.Severity == "ERROR");
        int warningCount = diagnostics.Count(d => d.Severity == "WARNING");

        string gameTag = config.XY ? "XY" : config.ORAS ? "ORAS" : config.USUM ? "USUM" : "SM";
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string txtPath = null;
        string jsonPath = null;

        if (options.WriteUserSpoilerTxt)
        {
            txtPath = Path.Combine(outputDirectory, $"SpoilerLog_{gameTag}_{stamp}.txt");
            WriteSpoilerTxt(
                txtPath, gameTag, binaryPatches, starterEntries, tmList, hmList, tutorEntries,
                tradeEntries, fieldItems, marts, giftsAndStatic, wildAreas, trainers, speciesList, moveList,
                options, diagnostics, speciesNames, moveNames, itemNames);
        }

        if (options.WriteDevAuditJson)
        {
            jsonPath = Path.Combine(outputDirectory, $"AuditReport_{gameTag}_{stamp}.json");
            var payload = new
            {
                metadata = new
                {
                    generatedAtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    gameVersion = config.Version.ToString(),
                    generation = config.Generation,
                    maxSpeciesId = config.MaxSpeciesID,
                    totalMoves = config.Moves.Length - 1,
                },
                diagnostics = new
                {
                    errorCount,
                    warningCount,
                    issues = diagnostics,
                },
                modifiedFiles = modifiedFiles.Select(f => new
                {
                    side = f.IsExeFS ? "ExeFS" : "RomFS",
                    relativePath = f.RelativePath,
                    sizeBytes = f.SizeBytes,
                    reason = f.ChangeReason,
                }),
                binaryPatches = binaryPatches.Select(p => new
                {
                    id = p.Kind.ToString(),
                    name = p.Name,
                    supported = p.IsSupported,
                    touchesCro = p.TouchesCRO,
                    applied = p.IsApplied,
                    canRevert = p.CanRevert,
                    detail = p.Detail,
                }),
                starters = starterEntries,
                tms = tmList,
                hms = hmList,
                moveTutors = tutorEntries,
                inGameTrades = tradeEntries,
                fieldItems,
                marts,
                staticAndGifts = giftsAndStatic,
                wildEncounters = wildAreas,
                trainers,
                species = speciesList,
                moves = moveList,
            };

            var jsonOpts = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            File.WriteAllText(jsonPath, JsonSerializer.Serialize(payload, jsonOpts), Encoding.UTF8);
        }

        return new AuditExportResult(txtPath, jsonPath, errorCount, warningCount);
    }

    private sealed record StarterStageAudit(int SpeciesId, string Species, int Form, int MinLevel);
    private sealed record StarterAuditEntry(int Slot, int SpeciesId, string Species, int Form, List<StarterStageAudit> EvolutionChain);
    private sealed record TmDataEntry(int Number, ushort MoveId, string MoveName, string TypeName, int Category, int Power);
    private sealed record TutorAuditEntry(int Index, string Location, ushort MoveId, string MoveName, string TypeName, ushort BP, bool Paired);
    private sealed record TradeAuditEntry(int Index, string Location, ushort GivenSpeciesId, string GivenSpecies, byte Form, ushort RequestedSpeciesId, string RequestedSpecies, byte Level, ushort HeldItemId, string HeldItem, string Ability, string Nature, int[] IVs, string Nickname, string OTName);
    private sealed record FieldItemAuditEntry(int Index, string Category, ushort ItemId, string ItemName, bool IsTM, bool IsModifiable);
    private sealed record MartItemAudit(int Slot, ushort ItemId, string ItemName, int BuyPrice);
    private sealed record MartAuditEntry(int ShopIndex, string Location, List<MartItemAudit> Items);
    private sealed record StaticGiftAuditEntry(string Kind, int Index, ushort SpeciesId, string Species, int Form, int Level, int HeldItemId, string HeldItem, bool ShinyLock);
    private sealed record WildSlotAudit(string EncType, ushort SpeciesId, string Species, int Form, int MinLevel, int MaxLevel, string TimeOrTable);
    private sealed record WildAreaAuditEntry(int AreaIndex, string Location, List<WildSlotAudit> Slots);
    private sealed record TrainerPokemonAudit(int Slot, ushort SpeciesId, string Species, int Form, int Level, int HeldItemId, string HeldItem, int AbilitySlot, int[] Moves, string[] MoveNames);
    private sealed record TrainerAuditEntry(int TrainerId, string TrainerClass, string Name, bool IsImportant, bool IsRival, int NumPokemon, uint AI, List<TrainerPokemonAudit> Team);
    private sealed record SpeciesAuditEntry(int Id, string Name, string[] Types, int[] BaseStats, int BST, string[] Abilities, int CatchRate, int BaseExp);
    private sealed record MoveAuditEntry(int Id, string Name, string Type, int Category, int Power, int Accuracy, int PP);

    private static void ReadTMsHMs(
        GameConfig config,
        string exeFSPath,
        string[] moveNames,
        string[] typeNames,
        List<TmDataEntry> tmList,
        List<TmDataEntry> hmList,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            string codePath = !string.IsNullOrEmpty(exeFSPath) ? ExeFS.FindCodeBin(exeFSPath) : null;
            if (string.IsNullOrEmpty(codePath) || !File.Exists(codePath))
                return;

            byte[] data = File.ReadAllBytes(codePath);
            if (data.Length % 0x200 != 0)
                return;

            var tmSeen = new Dictionary<ushort, int>();
            if (config.Generation == 6)
            {
                int pos = Util.IndexOfBytes(data, Gen6TmSig, 0x400000, 0);
                if (pos < 0)
                    return;
                int ofs = pos + 8;

                var tmRaw = new List<ushort>();
                var hmRaw = new List<ushort>();
                if (config.ORAS)
                {
                    for (int i = 0; i < 92; i++) tmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                    for (int i = 92; i < 97; i++) hmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                    hmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * 97)));
                    for (int i = 98; i < 106; i++) tmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                    hmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * 106)));
                }
                else
                {
                    for (int i = 0; i < 92; i++) tmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                    for (int i = 92; i < 97; i++) hmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                    for (int i = 97; i < 105; i++) tmRaw.Add(BitConverter.ToUInt16(data, ofs + (2 * i)));
                }

                for (int i = 0; i < tmRaw.Count; i++) AddTm(tmList, i + 1, tmRaw[i], isTm: true);
                for (int i = 0; i < hmRaw.Count; i++) AddTm(hmList, i + 1, hmRaw[i], isTm: false);
            }
            else if (config.Generation == 7)
            {
                int pos = Util.IndexOfBytes(data, Gen7TmSig, 0x400000, 0);
                if (pos < 0)
                    return;
                int ofs = pos + Gen7TmSig.Length + (config.USUM ? 0x22 : 0);
                for (int i = 0; i < 100; i++)
                    AddTm(tmList, i + 1, BitConverter.ToUInt16(data, ofs + (2 * i)), isTm: true);
            }

            void AddTm(List<TmDataEntry> target, int num, ushort mvId, bool isTm)
            {
                string prefix = isTm ? $"TM{num:00}" : $"HM{num:00}";
                if (mvId == 0 || mvId >= config.Moves.Length)
                {
                    diagnostics.Add(new("ERROR", "TMs/HMs", prefix, $"Invalid move ID {mvId}."));
                    target.Add(new(num, mvId, $"Invalid (#{mvId})", "?", 0, 0));
                    return;
                }

                if (isTm)
                {
                    if (tmSeen.TryGetValue(mvId, out int prevNum))
                        diagnostics.Add(new("WARNING", "TMs/HMs", prefix, $"Duplicate TM move #{mvId} ({SafeText(moveNames, mvId)}), already assigned to TM{prevNum:00}."));
                    else
                        tmSeen[mvId] = num;
                }

                var mv = config.Moves[mvId];
                target.Add(new(num, mvId, SafeText(moveNames, mvId), SafeText(typeNames, mv.Type), mv.Category, mv.Power));
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "TMs/HMs", "Reader", $"Could not read TMs/HMs: {ex.Message}"));
        }
    }

    private static void ReadMoveTutors(
        GameConfig config,
        string romFSPath,
        string exeFSPath,
        string[] moveNames,
        string[] typeNames,
        List<TutorAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        if (!config.ORAS && !config.USUM)
            return;

        try
        {
            var handler = new MoveTutorHandler(config, romFSPath, exeFSPath);
            var slots = handler.Load();
            foreach (var s in slots)
            {
                if (s.CurrentMove == 0 || s.CurrentMove >= config.Moves.Length)
                    diagnostics.Add(new("ERROR", "MoveTutors", $"Slot {s.Index} ({s.LocationName})", $"Invalid move ID {s.CurrentMove}."));
                if (!s.IsPaired)
                    diagnostics.Add(new("WARNING", "MoveTutors", $"Slot {s.Index} ({s.LocationName})", "Tutor shop slot is not paired with Personal compatibility flags."));

                string tName = (s.CurrentMove > 0 && s.CurrentMove < config.Moves.Length)
                    ? SafeText(typeNames, config.Moves[s.CurrentMove].Type)
                    : "?";

                list.Add(new(s.Index, s.LocationName, s.CurrentMove, SafeText(moveNames, s.CurrentMove), tName, s.CurrentBP, s.IsPaired));
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "MoveTutors", "Reader", $"Could not read Move Tutors: {ex.Message}"));
        }
    }

    private static void ReadTrades(
        GameConfig config,
        string exeFSPath,
        string[] speciesNames,
        string[] itemNames,
        string[] abilityNames,
        string[] natures,
        List<TradeAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            var handler = new InGameTradeHandler(config, exeFSPath);
            var trades = handler.Load();
            foreach (var t in trades)
            {
                if (t.CurrentGivenSpecies == 0 || t.CurrentGivenSpecies > config.MaxSpeciesID)
                    diagnostics.Add(new("ERROR", "InGameTrades", $"Trade {t.Index} ({t.LocationHint})", $"Invalid given species #{t.CurrentGivenSpecies}."));
                // RequestedSpecies == 0 is valid in Gen 6 ("Any Pokémon" NPC exchanges/gifts)
                if (t.CurrentRequestedSpecies > config.MaxSpeciesID)
                    diagnostics.Add(new("ERROR", "InGameTrades", $"Trade {t.Index} ({t.LocationHint})", $"Invalid requested species #{t.CurrentRequestedSpecies}."));

                string abStr = t.CurrentAbility == 255 ? "Random" : $"Slot {t.CurrentAbility + 1}";
                string natStr = t.CurrentNature == 255 ? "Random" : SafeText(natures, t.CurrentNature);
                string reqName = t.CurrentRequestedSpecies == 0 ? "(Any Pokémon)" : SafeText(speciesNames, t.CurrentRequestedSpecies);
                list.Add(new(
                    t.Index,
                    t.LocationHint,
                    t.CurrentGivenSpecies,
                    SafeText(speciesNames, t.CurrentGivenSpecies),
                    t.CurrentForm,
                    t.CurrentRequestedSpecies,
                    reqName,
                    t.CurrentLevel,
                    t.CurrentHeldItem,
                    t.CurrentHeldItem == 0 ? "(None)" : SafeText(itemNames, t.CurrentHeldItem),
                    abStr,
                    natStr,
                    (int[])t.CurrentIVs.Clone(),
                    t.CurrentNickname,
                    t.CurrentOTName));
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "InGameTrades", "Reader", $"Could not read In-Game Trades: {ex.Message}"));
        }
    }

    private static void ReadFieldItems(
        GameConfig config,
        string exeFSPath,
        string[] itemNames,
        List<FieldItemAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            var handler = new FieldItemHandler(config, exeFSPath);
            var slots = handler.Load();
            foreach (var s in slots)
            {
                if (s.CurrentItemId >= itemNames.Length || (s.IsModifiable && s.CurrentItemId == 0))
                    diagnostics.Add(new("ERROR", "FieldItems", $"Slot {s.Index} ({s.Category})", $"Invalid item ID #{s.CurrentItemId}."));

                list.Add(new(s.Index, s.Category, s.CurrentItemId, SafeText(itemNames, s.CurrentItemId), s.IsTM, s.IsModifiable));
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "FieldItems", "Reader", $"Could not read Field Items: {ex.Message}"));
        }
    }

    private static Dictionary<ushort, int> ReadItemPrices(GameConfig config)
    {
        var prices = new Dictionary<ushort, int>();
        try
        {
            byte[][] files = config.GetGARCData("item").Files;
            for (int i = 0; i < files.Length; i++)
            {
                if (files[i].Length >= 2)
                    prices[(ushort)i] = new Item(files[i]).BuyPrice;
            }
        }
        catch
        {
        }
        return prices;
    }

    private static void ReadMarts(
        GameConfig config,
        string romFSPath,
        string exeFSPath,
        string[] itemNames,
        Dictionary<ushort, int> itemPrices,
        List<MartAuditEntry> marts,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            byte[] counts;
            string[] locs;
            byte[] bin;
            int ofs;

            if (config.Generation == 6)
            {
                string codePath = !string.IsNullOrEmpty(exeFSPath) ? ExeFS.FindCodeBin(exeFSPath) : null;
                if (string.IsNullOrEmpty(codePath) || !File.Exists(codePath))
                    return;
                bin = File.ReadAllBytes(codePath);
                if (bin.Length % 0x200 != 0)
                    return;

                int pos = Util.IndexOfBytes(bin, Gen6MartSig, 0x400000, 0);
                ofs = pos >= 0 ? pos + Gen6MartSig.Length : -1;
                if (ofs < 0)
                {
                    pos = Util.IndexOfBytes(bin, Gen6MartPatchedSig, 0x400000, 0);
                    if (pos >= 0) ofs = pos + Gen6MartPatchedSig.Length;
                }
                if (ofs < 0)
                    return;

                counts = config.ORAS
                    ? [3, 10, 14, 17, 18, 19, 19, 19, 19, 1, 9, 6, 4, 3, 8, 8, 3, 3, 4, 3, 6, 8, 7, 4]
                    : [2, 11, 14, 17, 18, 19, 19, 19, 19, 1, 4, 10, 3, 9, 1, 1, 3, 3, 5, 5, 6, 7, 5, 5, 8, 3];
                locs = config.ORAS
                    ? [
                        "No Badges [After Dex]", "1 Badge", "2 Badges", "3 Badges", "4 Badges", "5 Badges", "6 Badges", "7 Badges", "8 Badges",
                        "No Badges [Before Dex]",
                        "Slateport [Incenses]", "Slateport [Vitamins]", "Slateport [TMs]", "Rustboro [Poké Balls]", "Slateport [X Items]",
                        "Mauville [TMs]", "Verdanturf [Poké Balls]", "Fallarbor [Poké Balls]", "Lavaridge [Herbs]",
                        "Lilycove 2F [Run Away]", "Lilycove 3F [Vitamins]", "Lilycove 3F [X Items]", "Lilycove 4F [Offensive TMs]", "Lilycove 4F [Defensive TMs]",
                      ]
                    : [
                        "No Badges", "1 Badge", "2 Badges", "3 Badges", "4 Badges", "5 Badges", "6 Badges", "7 Badges", "8 Badges",
                        "Unused",
                        "Lumiose [Herboriste]", "Lumiose [Poké Ball Boutique]", "Lumiose [Stone Emporium]", "Coumarine [Incenses]", "Aquacorde [Poké Ball]", "Aquacorde [Potion]",
                        "Lumiose North [Poké Balls]", "Cyllage [Poké Balls]", "Shalour [TMs]", "Lumiose South [TMs]", "Laverre [Vitamins]",
                        "Snowbelle [Poké Balls]", "Kiloude [TMs]", "Anistar [TMs]", "Santalune [X Items]", "Coumarine [Poké Balls]",
                      ];
            }
            else if (config.Generation == 7)
            {
                string croPath = !string.IsNullOrEmpty(romFSPath) ? Path.Combine(romFSPath, "Shop.cro") : null;
                if (string.IsNullOrEmpty(croPath) || !File.Exists(croPath))
                    return;
                bin = File.ReadAllBytes(croPath);
                if (config.USUM)
                {
                    ofs = 0x50BC;
                    counts = bin.Skip(0x52D2 + 4 + 7).TakeWhile(z => (sbyte)z > 0).ToArray();
                    locs =
                    [
                        "No Trials", "1 Trial", "2 Trials", "3 Trials", "4 Trials", "5 Trials", "6 Trials", "7 Trials",
                        "Konikoni [Incenses]", "Konikoni [Herbs]", "Hau'oli [X Items]", "Route 2 [Misc]",
                        "Heahea [TMs]", "Royal Avenue [TMs]", "Route 8 [Misc]", "Paniola [Poké Balls]",
                        "Malie [TMs]", "Mount Hokulani [Vitamins]", "Seafolk [TMs]", "Konikoni [TMs]",
                        "Konikoni [Stones]", "Thrifty Left [Balls]", "Thrifty Middle [Misc]", "Thrifty Right [Souvenir]",
                        "Route 3 [X Items]", "Konikoni [X Items]", "Tapu Village [X Items]", "Mount Lanakila [X Items]",
                    ];
                }
                else
                {
                    int pos = Util.IndexOfBytes(bin, SmMartSig, 0x5000, 0);
                    if (pos < 0)
                        return;
                    ofs = pos + SmMartSig.Length;
                    counts = [9, 11, 13, 15, 17, 19, 20, 21, 9, 4, 8, 12, 5, 4, 11, 3, 10, 6, 10, 6, 4, 5, 7, 1];
                    locs =
                    [
                        "No Trials", "1 Trial", "2 Trials", "3 Trials", "4 Trials", "5 Trials", "6 Trials", "7 Trials",
                        "Konikoni [Incenses]", "Konikoni [Herbs]", "Hau'oli [X Items]", "Route 2 [Misc]",
                        "Heahea [TMs]", "Royal Avenue [TMs]", "Route 8 [Misc]", "Paniola [Poké Balls]",
                        "Malie [TMs]", "Mount Hokulani [Vitamins]", "Seafolk [TMs]", "Konikoni [TMs]",
                        "Konikoni [Stones]", "Thrifty Left [Balls]", "Thrifty Middle [Misc]", "Thrifty Right [Souvenir]",
                    ];
                }
            }
            else
            {
                return;
            }

            int cursor = ofs;
            for (int s = 0; s < counts.Length && s < locs.Length; s++)
            {
                string locName = locs[s];
                var items = new List<MartItemAudit>();
                var seenInShop = new HashSet<ushort>();
                for (int k = 0; k < counts[s]; k++)
                {
                    ushort id = BitConverter.ToUInt16(bin, cursor + (k * 2));
                    int price = itemPrices.GetValueOrDefault(id, -1);
                    if (id == 0 || id >= itemNames.Length)
                        diagnostics.Add(new("ERROR", "Marts", $"{locName} slot {k}", $"Invalid item ID #{id}."));
                    else if (price == 0)
                        diagnostics.Add(new("WARNING", "Marts", $"{locName} slot {k}", $"Item #{id} ({SafeText(itemNames, id)}) has BuyPrice = 0 ₽."));
                    if (id != 0 && !seenInShop.Add(id))
                        diagnostics.Add(new("WARNING", "Marts", $"{locName}", $"Duplicate item #{id} ({SafeText(itemNames, id)}) in the same mart."));

                    items.Add(new(k, id, SafeText(itemNames, id), price));
                }
                marts.Add(new(s, locName, items));
                cursor += counts[s] * 2;
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "Marts", "Reader", $"Could not read Poké Marts: {ex.Message}"));
        }
    }

    private static void ReadStaticAndGifts(
        GameConfig config,
        string romFSPath,
        string[] speciesNames,
        string[] itemNames,
        List<StaticGiftAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            if (config.Generation == 6)
            {
                string fieldCro = !string.IsNullOrEmpty(romFSPath) ? Path.Combine(romFSPath, "DllField.cro") : null;
                if (string.IsNullOrEmpty(fieldCro) || !File.Exists(fieldCro))
                    return;

                byte[] data = File.ReadAllBytes(fieldCro);
                int giftOfs = config.ORAS ? 0xF906C : 0xF805C;
                int giftSize = config.ORAS ? 0x24 : 0x18;
                int giftCount = config.ORAS ? 0x25 : 0x13;

                for (int i = 0; i < giftCount && giftOfs + ((i + 1) * giftSize) <= data.Length; i++)
                {
                    var g = new EncounterGift6(data.Skip(giftOfs + (i * giftSize)).Take(giftSize).ToArray(), config.ORAS);
                    if (g.Species == 0 || g.Species > config.MaxSpeciesID)
                        diagnostics.Add(new("ERROR", "Gifts", $"Gift {i}", $"Invalid species #{g.Species}."));
                    int held = Math.Max(0, g.HeldItem);
                    list.Add(new("Gift", i, g.Species, SafeText(speciesNames, g.Species), g.Form, g.Level, held, held == 0 ? "(None)" : SafeText(itemNames, held), g.ShinyLock));
                }

                int stOfs = config.ORAS ? 0xF1B20 : 0xEE46C;
                const int stSize = 0xC;
                int stCount = config.ORAS ? 0x3B : 0xD;
                for (int i = 0; i < stCount && stOfs + ((i + 1) * stSize) <= data.Length; i++)
                {
                    var s = new EncounterStatic6(data.Skip(stOfs + (i * stSize)).Take(stSize).ToArray());
                    if (s.Species == 0 || s.Species > config.MaxSpeciesID)
                        diagnostics.Add(new("ERROR", "Static", $"Static {i}", $"Invalid species #{s.Species}."));
                    int held = Math.Max(0, s.HeldItem);
                    list.Add(new("Static", i, s.Species, SafeText(speciesNames, s.Species), s.Form, s.Level, held, held == 0 ? "(None)" : SafeText(itemNames, held), s.ShinyLock));
                }
            }
            else if (config.Generation == 7)
            {
                var garc = config.GetGARCData("encounterstatic");
                byte[] giftsBytes = garc.Files[0];
                for (int i = 0; i + EncounterGift7.SIZE <= giftsBytes.Length; i += EncounterGift7.SIZE)
                {
                    var g = new EncounterGift7(giftsBytes.Skip(i).Take(EncounterGift7.SIZE).ToArray());
                    int idx = i / EncounterGift7.SIZE;
                    if (g.Species == 0 || g.Species > config.MaxSpeciesID)
                        diagnostics.Add(new("ERROR", "Gifts", $"Gift {idx}", $"Invalid species #{g.Species}."));
                    int held = Math.Max(0, g.HeldItem);
                    list.Add(new("Gift", idx, (ushort)g.Species, SafeText(speciesNames, g.Species), g.Form, g.Level, held, held == 0 ? "(None)" : SafeText(itemNames, held), g.ShinyLock));
                }

                byte[] statBytes = garc.Files[1];
                for (int i = 0; i + EncounterStatic7.SIZE <= statBytes.Length; i += EncounterStatic7.SIZE)
                {
                    var s = new EncounterStatic7(statBytes.Skip(i).Take(EncounterStatic7.SIZE).ToArray());
                    int idx = i / EncounterStatic7.SIZE;
                    if (s.Species == 0 || s.Species > config.MaxSpeciesID)
                        diagnostics.Add(new("ERROR", "Static", $"Static {idx}", $"Invalid species #{s.Species}."));
                    int held = Math.Max(0, s.HeldItem);
                    list.Add(new("Static", idx, (ushort)s.Species, SafeText(speciesNames, s.Species), s.Form, s.Level, held, held == 0 ? "(None)" : SafeText(itemNames, held), s.ShinyLock));
                }
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "StaticAndGifts", "Reader", $"Could not read static/gift encounters: {ex.Message}"));
        }
    }

    private static void ReadWildEncounters(
        GameConfig config,
        string[] speciesNames,
        List<WildAreaAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            var metList = config.GetText(TextName.metlist_000000);
            if (config.Generation == 6)
            {
                var encLz = config.GetlzGARCData("encdata");
                int encCount = encLz.FileCount;
                if (encCount < 3)
                    return;

                byte[] zonedata = encLz[0];
                int skip = config.ORAS ? 2 : 1;
                (string Label, int Count)[] groups = config.ORAS
                    ? [("Grass", 12), ("Tall Grass", 12), ("Swarm", 3), ("Surf", 5), ("Rock Smash", 5), ("Old Rod", 3), ("Good Rod", 3), ("Super Rod", 3), ("Horde 60%", 5), ("Horde 35%", 5), ("Horde 5%", 5)]
                    : [("Grass", 12), ("Rough Terrain", 12), ("Yellow Flowers", 12), ("Purple Flowers", 12), ("Red Flowers", 12), ("Surf", 5), ("Rock Smash", 5), ("Old Rod", 3), ("Good Rod", 3), ("Super Rod", 3), ("Horde 60%", 5), ("Horde 35%", 5), ("Horde 5%", 5)];

                for (int f = skip; f < encCount; f++)
                {
                    byte[] raw = encLz[f];
                    if (raw.Length < 0x18)
                        continue;

                    int offset = BitConverter.ToInt32(raw, 0x10) + (config.ORAS ? 0xE : 0x10);
                    int endLimit = config.ORAS ? BitConverter.ToInt32(raw, 0x14) : raw.Length;
                    int minLen = config.ORAS ? 0xF6 : 0x178;
                    if (endLimit - offset < minLen || offset < 0)
                        continue;

                    int locIdx = f - skip;
                    int indNum = (locIdx * 56) + 0x1C;
                    string locName = indNum + 1 < zonedata.Length
                        ? SafeText(metList, zonedata[indNum] + (0x100 * (zonedata[indNum + 1] & 1)))
                        : $"Area {locIdx:000}";

                    var slots = new List<WildSlotAudit>();
                    int slotIdx = 0;
                    foreach (var (label, cnt) in groups)
                    {
                        for (int k = 0; k < cnt; k++)
                        {
                            int p = offset + (slotIdx * 4);
                            slotIdx++;
                            if (p + 4 > raw.Length)
                                break;
                            ushort word = BitConverter.ToUInt16(raw, p);
                            ushort sp = (ushort)(word & 0x7FF);
                            int form = word >> 11;
                            int minLv = raw[p + 2];
                            int maxLv = raw[p + 3];
                            if (sp == 0)
                                continue;
                            if (sp > config.MaxSpeciesID)
                                diagnostics.Add(new("ERROR", "WildEncounters", $"{locIdx:000} {locName}", $"Invalid wild species #{sp} in {label}."));
                            slots.Add(new(label, sp, SafeText(speciesNames, sp), form, minLv, maxLv, "Standard"));
                        }
                    }

                    if (slots.Count > 0)
                        list.Add(new(locIdx, $"{locIdx:000} - {locName}", slots));
                }
            }
            else if (config.Generation == 7)
            {
                var ed = config.GetlzGARCData("encdata");
                var zd = config.GetlzGARCData("zonedata");
                var wd = config.GetlzGARCData("worlddata");
                var areas = Area7.GetArray(ed, zd, wd, metList);
                for (int a = 0; a < areas.Length; a++)
                {
                    var area = areas[a];
                    if (!area.HasTables)
                        continue;

                    var slots = new List<WildSlotAudit>();
                    for (int t = 0; t < area.Tables.Count; t++)
                    {
                        var table = area.Tables[t];
                        string tableLabel = $"Table {(t / 2) + 1} ({(t % 2 == 0 ? "Day" : "Night")})";
                        for (int b = 0; b < table.Encounter7s.Length; b++)
                        {
                            string slotType = b == 0 ? "Main" : b == 8 ? "Weather" : $"SOS {b}";
                            foreach (var enc in table.Encounter7s[b])
                            {
                                if (enc.Species == 0)
                                    continue;
                                if (enc.Species > config.MaxSpeciesID)
                                    diagnostics.Add(new("ERROR", "WildEncounters", area.Name, $"Invalid wild species #{enc.Species} ({tableLabel} / {slotType})."));
                                slots.Add(new(slotType, (ushort)enc.Species, SafeText(speciesNames, (int)enc.Species), (int)enc.Forme, table.MinLevel, table.MaxLevel, tableLabel));
                            }
                        }
                    }

                    if (slots.Count > 0)
                        list.Add(new(a, area.Name, slots));
                }
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "WildEncounters", "Reader", $"Could not read wild encounters: {ex.Message}"));
        }
    }

    private static void ReadTrainers(
        GameConfig config,
        RivalStarterHandler rivalHandler,
        string[] speciesNames,
        string[] moveNames,
        string[] itemNames,
        string[] abilityNames,
        string[] trainerNames,
        string[] trainerClasses,
        List<TrainerAuditEntry> list,
        List<AuditDiagnostic> diagnostics)
    {
        try
        {
            byte[][] trd = config.GetGARCData("trdata").Files;
            byte[][] trp = config.GetGARCData("trpoke").Files;
            int[] importantIds = config.Generation == 7
                ? (config.USUM ? Legal.ImportantTrainers_USUM : Legal.ImportantTrainers_SM)
                : [];

            for (int i = 0; i < trd.Length && i < trp.Length; i++)
            {
                if (trd[i].Length == 0 || trp[i].Length == 0)
                    continue;

                bool isRival = rivalHandler?.IsRivalTrainer(i) ?? false;
                if (config.Generation == 6)
                {
                    if (i == 0)
                        continue;
                    var t = new TrainerData6(trd[i], trp[i], config.ORAS);
                    string cls = SafeText(trainerClasses, t.Class);
                    string nm = SafeText(trainerNames, i);
                    bool isImp = isRival || cls.Contains("Leader", StringComparison.OrdinalIgnoreCase)
                        || cls.Contains("Elite", StringComparison.OrdinalIgnoreCase)
                        || cls.Contains("Champion", StringComparison.OrdinalIgnoreCase);

                    var team = new List<TrainerPokemonAudit>(t.Team.Length);
                    for (int s = 0; s < t.Team.Length; s++)
                    {
                        var pk = t.Team[s];
                        int[] mvs = pk.Moves.Select(m => (int)m).ToArray();
                        string[] mvStrs = mvs.Select(m => m == 0 ? "-" : SafeText(moveNames, m)).ToArray();
                        AuditTrainerPokemon(config, $"TR#{i} {cls} {nm} (Slot {s + 1})", pk.Species, pk.Form, pk.Level, pk.Item, mvs, t.Moves, speciesNames, moveNames, diagnostics);
                        team.Add(new(s + 1, pk.Species, SafeText(speciesNames, pk.Species), pk.Form, pk.Level, pk.Item, pk.Item == 0 ? "(None)" : SafeText(itemNames, pk.Item), pk.Ability, mvs, mvStrs));
                    }
                    list.Add(new(i, cls, nm, isImp, isRival, t.NumPokemon, t.AI, team));
                }
                else if (config.Generation == 7)
                {
                    var t = new TrainerData7(trd[i], trp[i]);
                    if (t.Pokemon.Count == 0)
                        continue;
                    string cls = SafeText(trainerClasses, t.TrainerClass);
                    string nm = SafeText(trainerNames, i);
                    bool isImp = isRival || importantIds.Contains(i);

                    var team = new List<TrainerPokemonAudit>(t.Pokemon.Count);
                    for (int s = 0; s < t.Pokemon.Count; s++)
                    {
                        var pk = t.Pokemon[s];
                        int[] mvs = pk.Moves.ToArray();
                        string[] mvStrs = mvs.Select(m => m == 0 ? "-" : SafeText(moveNames, m)).ToArray();
                        AuditTrainerPokemon(config, $"TR#{i} {cls} {nm} (Slot {s + 1})", pk.Species, pk.Form, pk.Level, pk.Item, mvs, hasCustomMoves: mvs.Any(m => m != 0), speciesNames, moveNames, diagnostics);
                        team.Add(new(s + 1, (ushort)pk.Species, SafeText(speciesNames, pk.Species), pk.Form, pk.Level, pk.Item, pk.Item == 0 ? "(None)" : SafeText(itemNames, pk.Item), pk.Ability, mvs, mvStrs));
                    }
                    list.Add(new(i, cls, nm, isImp, isRival, t.NumPokemon, (uint)t.AI, team));
                }
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("ERROR", "Trainers", "Reader", $"Could not read Trainers: {ex.Message}"));
        }
    }

    private static void AuditTrainerPokemon(
        GameConfig config,
        string label,
        int species,
        int form,
        int level,
        int item,
        int[] moves,
        bool hasCustomMoves,
        string[] speciesNames,
        string[] moveNames,
        List<AuditDiagnostic> diagnostics)
    {
        if (species <= 0 || species > config.MaxSpeciesID)
            diagnostics.Add(new("ERROR", "Trainers", label, $"Invalid species ID #{species}."));
        if (level is <= 0 or > 100)
            diagnostics.Add(new("ERROR", "Trainers", label, $"Out-of-range level {level}."));

        if (RivalStarterHandler.IsMegaStone(item))
        {
            // Verify Mega Stone actually belongs to this species (or if already in form > 0, check possible collision)
            bool compatible = DoesSpeciesMatchMegaStone(species, item);
            if (!compatible)
                diagnostics.Add(new("WARNING", "Trainers", label, $"Species #{species} ({SafeText(speciesNames, species)}) holds incompatible Mega Stone #{item}."));
            else if (form != 0)
                diagnostics.Add(new("WARNING", "Trainers", label, $"Species #{species} ({SafeText(speciesNames, species)}) already starts in Form {form} while holding Mega Stone #{item}."));
        }

        if (hasCustomMoves)
        {
            if (moves.All(m => m == 0))
                diagnostics.Add(new("WARNING", "Trainers", label, "Custom moves enabled but all 4 moves are empty."));

            var seen = new HashSet<int>();
            foreach (int mv in moves)
            {
                if (mv == 0)
                    continue;
                if (mv < 0 || mv >= config.Moves.Length)
                    diagnostics.Add(new("ERROR", "Trainers", label, $"Invalid move ID #{mv}."));
                else if (!seen.Add(mv))
                    diagnostics.Add(new("WARNING", "Trainers", label, $"Duplicate move #{mv} ({SafeText(moveNames, mv)}) on the same Pokémon."));
            }
        }
    }

    private static bool DoesSpeciesMatchMegaStone(int species, int item) => (species, item) switch
    {
        (3, 659) or (6, 660 or 678) or (9, 661) or (15, 770) or (18, 762) or (65, 679) or (80, 760)
        or (94, 656) or (115, 675) or (127, 671) or (130, 676) or (142, 672) or (150, 662 or 663)
        or (181, 658) or (208, 761) or (212, 670) or (214, 680) or (229, 666) or (248, 669)
        or (254, 753) or (257, 664) or (260, 752) or (282, 657) or (302, 754) or (303, 681)
        or (306, 667) or (308, 665) or (310, 682) or (319, 759) or (323, 767) or (334, 755)
        or (354, 668) or (359, 677) or (362, 763) or (373, 769) or (376, 758) or (380, 684)
        or (381, 685) or (428, 768) or (445, 683) or (448, 673) or (460, 674) or (475, 756)
        or (531, 757) or (719, 764) => true,
        _ => false,
    };

    private static List<SpeciesAuditEntry> ReadSpeciesAndAudit(
        GameConfig config,
        string[] speciesNames,
        string[] typeNames,
        string[] abilityNames,
        List<AuditDiagnostic> diagnostics)
    {
        var list = new List<SpeciesAuditEntry>();
        try
        {
            var table = config.Personal.Table;
            for (int i = 1; i <= config.MaxSpeciesID && i < table.Length; i++)
            {
                var p = table[i];
                list.Add(new(
                    i,
                    SafeText(speciesNames, i),
                    p.Types.Select(t => SafeText(typeNames, t)).Distinct().ToArray(),
                    p.Stats,
                    p.BST,
                    p.Abilities.Select(a => SafeText(abilityNames, a)).ToArray(),
                    p.CatchRate,
                    p.BaseEXP));

                if (i < config.Evolutions.Length && config.Evolutions[i]?.PossibleEvolutions != null)
                {
                    foreach (var evo in config.Evolutions[i].PossibleEvolutions)
                    {
                        if (evo.Method == 0)
                            continue;
                        if (evo.Species == i)
                            diagnostics.Add(new("ERROR", "Evolutions", $"#{i} {SafeText(speciesNames, i)}", "Self-referencing evolution loop detected."));
                        else if (evo.Species <= 0 || evo.Species > config.MaxSpeciesID)
                            diagnostics.Add(new("ERROR", "Evolutions", $"#{i} {SafeText(speciesNames, i)}", $"Invalid evolution target species #{evo.Species}."));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add(new("WARNING", "Species", "Reader", $"Could not inspect species/evolutions: {ex.Message}"));
        }
        return list;
    }

    private static List<MoveAuditEntry> ReadMoves(GameConfig config, string[] moveNames, string[] typeNames)
    {
        var list = new List<MoveAuditEntry>();
        for (int i = 1; i < config.Moves.Length; i++)
        {
            var m = config.Moves[i];
            list.Add(new(i, SafeText(moveNames, i), SafeText(typeNames, m.Type), m.Category, m.Power, m.Accuracy, m.PP));
        }
        return list;
    }

    private static void WriteSpoilerTxt(
        string path,
        string gameTag,
        List<BinaryPatchStatus> binaryPatches,
        List<StarterAuditEntry> starters,
        List<TmDataEntry> tmList,
        List<TmDataEntry> hmList,
        List<TutorAuditEntry> tutorEntries,
        List<TradeAuditEntry> tradeEntries,
        List<FieldItemAuditEntry> fieldItems,
        List<MartAuditEntry> marts,
        List<StaticGiftAuditEntry> staticGifts,
        List<WildAreaAuditEntry> wildAreas,
        List<TrainerAuditEntry> trainers,
        List<SpeciesAuditEntry> speciesList,
        List<MoveAuditEntry> moveList,
        SpoilerExportOptions options,
        List<AuditDiagnostic> diagnostics,
        string[] speciesNames,
        string[] moveNames,
        string[] itemNames)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== pk3DS Spoiler Log ({gameTag}) - {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
        sb.AppendLine($"Diagnostics summary: {diagnostics.Count(d => d.Severity == "ERROR")} errors, {diagnostics.Count(d => d.Severity == "WARNING")} warnings.");

        var appliedPatches = binaryPatches.Where(p => p.IsSupported && p.IsApplied).ToList();
        if (appliedPatches.Count > 0)
        {
            sb.AppendLine("Active 3DS Binary Patches: " + string.Join(", ", appliedPatches.Select(p => p.Name)));
        }
        sb.AppendLine();

        if (options.IncludeStarters && starters.Count > 0)
        {
            sb.AppendLine("=== STARTERS ===");
            foreach (var st in starters)
            {
                string formStr = st.Form > 0 ? $" (Form {st.Form})" : "";
                sb.AppendLine($"Slot {st.Slot}: {st.Species}{formStr}");
            }
            sb.AppendLine();
        }

        if (options.IncludeTMsHMs && (tmList.Count > 0 || hmList.Count > 0))
        {
            sb.AppendLine("=== TMs & HMs ===");
            foreach (var tm in tmList)
                sb.AppendLine($"TM{tm.Number:00}: {tm.MoveName} [{tm.TypeName}]");
            foreach (var hm in hmList)
                sb.AppendLine($"HM{hm.Number:00}: {hm.MoveName} [{hm.TypeName}]");
            sb.AppendLine();
        }

        if (options.IncludeMoveTutors && tutorEntries.Count > 0)
        {
            sb.AppendLine("=== MOVE TUTORS ===");
            foreach (var t in tutorEntries)
                sb.AppendLine($"[{t.Location}] {t.MoveName} [{t.TypeName}] ({t.BP} BP)");
            sb.AppendLine();
        }

        if (options.IncludeTrades && tradeEntries.Count > 0)
        {
            sb.AppendLine("=== IN-GAME TRADES ===");
            foreach (var t in tradeEntries)
                sb.AppendLine($"[{t.Location}] Give {t.RequestedSpecies} -> Receive {t.GivenSpecies} (Lv {t.Level}, Held: {t.HeldItem}, OT: {t.OTName})");
            sb.AppendLine();
        }

        if (options.IncludeFieldItems && fieldItems.Count > 0)
        {
            sb.AppendLine("=== FIELD ITEMS ===");
            foreach (var fi in fieldItems)
                sb.AppendLine($"#{fi.Index:000} [{fi.Category}] {fi.ItemName}");
            sb.AppendLine();
        }

        if (options.IncludeMarts && marts.Count > 0)
        {
            sb.AppendLine("=== POKÉ MARTS ===");
            foreach (var m in marts)
                sb.AppendLine($"[{m.Location}] " + string.Join(", ", m.Items.Select(i => $"{i.ItemName} ({i.BuyPrice} ₽)")));
            sb.AppendLine();
        }

        if (options.IncludeStaticGifts && staticGifts.Count > 0)
        {
            sb.AppendLine("=== STATIC & GIFT ENCOUNTERS ===");
            foreach (var sg in staticGifts)
            {
                string formStr = sg.Form > 0 ? $" (Form {sg.Form})" : "";
                sb.AppendLine($"[{sg.Kind} #{sg.Index:00}] Lv {sg.Level} {sg.Species}{formStr} @ {sg.HeldItem}");
            }
            sb.AppendLine();
        }

        if (options.IncludeWildEncounters && wildAreas.Count > 0)
        {
            sb.AppendLine("=== WILD ENCOUNTERS ===");
            foreach (var area in wildAreas)
            {
                sb.AppendLine($"-- {area.Location} --");
                var grouped = area.Slots
                    .GroupBy(s => s.TimeOrTable == "Standard" ? s.EncType : $"{s.TimeOrTable} - {s.EncType}");
                foreach (var g in grouped)
                {
                    string entries = string.Join(", ", g.Select(s => $"{s.Species} Lv{s.MinLevel}-{s.MaxLevel}").Distinct());
                    sb.AppendLine($"  {g.Key}: {entries}");
                }
            }
            sb.AppendLine();
        }

        if (options.IncludeTrainers && trainers.Count > 0)
        {
            sb.AppendLine(options.KeyTrainersOnly ? "=== KEY TRAINERS ===" : "=== TRAINERS ===");
            foreach (var tr in trainers.Where(t => !options.KeyTrainersOnly || t.IsImportant))
            {
                string tag = tr.IsRival ? " [RIVAL]" : tr.IsImportant ? " [KEY]" : "";
                sb.AppendLine($"TR#{tr.TrainerId:000}{tag} {tr.TrainerClass} {tr.Name}:");
                foreach (var pk in tr.Team)
                {
                    string formStr = pk.Form > 0 ? $" (F{pk.Form})" : "";
                    string mvList = string.Join(" / ", pk.MoveNames.Where(m => m != "-"));
                    sb.AppendLine($"  - Lv{pk.Level} {pk.Species}{formStr} @ {pk.HeldItem}" + (mvList.Length > 0 ? $" [{mvList}]" : ""));
                }
            }
            sb.AppendLine();
        }

        if (options.IncludeSpeciesAndMoves)
        {
            sb.AppendLine("=== POKÉMON BASE STATS & ABILITIES ===");
            foreach (var sp in speciesList)
            {
                sb.AppendLine($"#{sp.Id:000} {sp.Name} [{string.Join("/", sp.Types)}] BST {sp.BST} ({string.Join("/", sp.BaseStats)}) | Abilities: {string.Join(", ", sp.Abilities)} | CR={sp.CatchRate}");
            }
            sb.AppendLine();
            sb.AppendLine("=== MOVES ===");
            foreach (var mv in moveList)
            {
                sb.AppendLine($"#{mv.Id:000} {mv.Name} [{mv.Type}] Cat={mv.Category} Pow={mv.Power} Acc={mv.Accuracy} PP={mv.PP}");
            }
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static string SafeText(string[] table, int idx)
        => idx >= 0 && table != null && idx < table.Length ? table[idx] : $"#{idx}";
}
