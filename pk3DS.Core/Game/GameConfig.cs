using System;
using System.IO;
using System.Linq;
using pk3DS.Core.CTR;
using pk3DS.Core.Structures.PersonalInfo;
using pk3DS.Core.Structures;

namespace pk3DS.Core;

public class GameConfig
{
    private const int FILECOUNT_XY = 271;
    private const int FILECOUNT_ORASDEMO = 301;
    private const int FILECOUNT_ORAS = 299;
    private const int FILECOUNT_SMDEMO = 239;
    private const int FILECOUNT_SM = 311;
    private const int FILECOUNT_USUM = 333;
    public readonly GameVersion Version = GameVersion.Invalid;

    public GARCReference[] Files { get; private set; }
    public TextVariableCode[] Variables { get; private set; }
    public TextReference[] GameText { get; private set; }
    public GameInfo Info { get; private set; }

    /// <summary>
    /// Whether or not to remap characters in text files to proper unicode. Defaults to false.
    /// </summary>
    /// <remarks>
    /// This will enable the display of ♂ and ♀, but may interfere with text editing. Set this to true if you're not going to change any text, otherwise set it to false.
    /// </remarks>
    public bool RemapCharacters { get; set; } = false;

    public GameConfig(int fileCount)
    {
        GameVersion game = fileCount switch
        {
            FILECOUNT_XY => GameVersion.XY,
            FILECOUNT_ORASDEMO => GameVersion.ORASDEMO,
            FILECOUNT_ORAS => GameVersion.ORAS,
            FILECOUNT_SMDEMO => GameVersion.SMDEMO,
            FILECOUNT_SM => GameVersion.SM,
            FILECOUNT_USUM => GameVersion.USUM,
            _ => GameVersion.Invalid,
        };
        if (game == GameVersion.Invalid)
            return;

        Version = game;
    }

    public GameConfig(GameVersion game)
    {
        Version = game;
    }

    private void GetGameData(GameVersion game)
    {
        switch (game)
        {
            case GameVersion.XY:
                Files = GARCReference.GARCReference_XY;
                Variables = TextVariableCode.VariableCodes_XY;
                GameText = TextReference.GameText_XY;
                break;

            case GameVersion.ORASDEMO:
            case GameVersion.ORAS:
                Files = GARCReference.GARCReference_AO;
                Variables = TextVariableCode.VariableCodes_AO;
                GameText = TextReference.GameText_AO;
                break;

            case GameVersion.SMDEMO:
                Files = GARCReference.GARCReference_SMDEMO;
                Variables = TextVariableCode.VariableCodes_SM;
                GameText = TextReference.GameText_SMDEMO;
                break;
            case GameVersion.SN:
            case GameVersion.MN:
            case GameVersion.SM:
                Files = GARCReference.GARCReference_SN;
                if (new FileInfo(Path.Combine(RomFS, GetGARCFileName("encdata"))).Length == 0)
                    Files = GARCReference.GARCReference_MN;
                Variables = TextVariableCode.VariableCodes_SM;
                GameText = TextReference.GameText_SM;
                break;
            case GameVersion.US:
            case GameVersion.UM:
            case GameVersion.USUM:
                Files = GARCReference.GARCReference_US;
                if (new FileInfo(Path.Combine(RomFS, GetGARCFileName("encdata"))).Length == 0)
                    Files = GARCReference.GARCReference_UM;
                Variables = TextVariableCode.VariableCodes_SM;
                GameText = TextReference.GameText_USUM;
                break;
        }
    }

    public void Initialize(string romFSpath, string exeFSpath, int lang)
    {
        RomFS = romFSpath;
        ExeFS = exeFSpath;
        Language = lang;
        GetGameData(Version);
        InitializeAll();
    }

    public void InitializeAll()
    {
        InitializePersonal();
        InitializeLearnset();
        InitializeGameText();
        InitializeMoves();
        InitializeEvos();
        InitializeGameInfo();
    }

    public void InitializePersonal()
    {
        GARCPersonal = GetGARCData("personal");
        Personal = new PersonalTable(GARCPersonal.GetFile(GARCPersonal.FileCount - 1), Version);
    }

    public void InitializeLearnset()
    {
        GARCLearnsets = GetGARCData("levelup");
        switch (Generation)
        {
            case 6:
                Learnsets = GARCLearnsets.Files.Select(file => new Learnset6(file)).ToArray();
                break;
            case 7:
                Learnsets = GARCLearnsets.Files.Select(file => new Learnset6(file)).ToArray();
                break;
        }
    }

    public void InitializeGameText()
    {
        GARCGameText = GetGARCData("gametext");
        GameTextStrings = GARCGameText.Files.Select(file => new TextFile(this, file, RemapCharacters).Lines).ToArray();
    }

    public void InitializeMoves()
    {
        GARCMoves = GetGARCData("move");
        switch (Generation)
        {
            case 6:
                if (XY)
                    Moves = GARCMoves.Files.Select(file => new Move6(file)).ToArray();
                if (ORAS)
                    Moves = Mini.UnpackMini(GARCMoves.GetFile(0), "WD").Select(file => new Move6(file)).ToArray();
                break;
            case 7:
                Moves = Mini.UnpackMini(GARCMoves.GetFile(0), "WD").Select(file => new Move7(file)).ToArray();
                break;
        }
    }
    public void InitializeEvos()
    {
        var g = GetGARCData("evolution");
        byte[][] d = g.Files;
        switch (Generation)
        {
            case 6:
                Evolutions = d.Select(z => new EvolutionSet6(z)).ToArray();
                break;
            case 7:
                Evolutions = d.Select(z => new EvolutionSet7(z)).ToArray();
                break;
        }
    }

    private void InitializeGameInfo()
    {
        Info = new GameInfo(this);
    }

    public LazyGARCFile GetlzGARCData(string file)
    {
        var gr = GetGARCReference(file);
        gr = gr.LanguageVariant ? gr.GetRelativeGARC(Language, gr.Name) : gr;
        return new LazyGARCFile(GetlzGARC(file), gr, GetGARCPath(file));
    }

    public GARCFile GetGARCData(string file, bool skipRelative = false)
    {
        var gr = GetGARCReference(file);
        if (gr.LanguageVariant && !skipRelative)
            gr = gr.GetRelativeGARC(Language, gr.Name);
        return GetGARCByReference(gr);
    }

    public GARCFile GetGARCByReference(GARCReference gr)
    {
        try
        {
            string path = Path.Combine(RomFS, gr.Reference);
            return new(new GARC.MemGARC(File.ReadAllBytes(path)), gr, path);
        }
        catch (FormatException f)
        {
            var message = $"{gr.Name} - ({gr.Reference}) is apparently corrupt. Please restore the backup for this file." + f.Message;
            throw new FormatException(message, f);
        }
    }

    private string GetGARCPath(string file)
    {
        var gr = GetGARCReference(file);
        gr = gr.LanguageVariant ? gr.GetRelativeGARC(Language, gr.Name) : gr;
        string subloc = gr.Reference;
        return Path.Combine(RomFS, subloc);
    }

    private GARC.LazyGARC GetlzGARC(string file)
    {
        return new(File.ReadAllBytes(GetGARCPath(file)));
    }

    public string RomFS, ExeFS;

    public GARCReference GetGARCReference(string name) { return Files?.FirstOrDefault(f => f.Name == name); }
    public TextVariableCode GetVariableCode(string name) { return Variables?.FirstOrDefault(v => v.Name == name); }
    public TextVariableCode GetVariableName(int value) { return Variables?.FirstOrDefault(v => v.Code == value); }

    private TextReference GetGameText(TextName name) { return GameText.FirstOrDefault(f => f.Name == name); }
    public int GetGameTextIndex(TextName name) => GetGameText(name).Index;
    public TextData GetTextData(TextName file) => new(GetText(file));

    public string[] GetText(TextName file)
    {
        return (string[])GameTextStrings[GetGameText(file).Index].Clone();
    }

    public bool SetText(TextName file, string[] strings)
    {
        GameTextStrings[GetGameText(file).Index] = strings;
        return true;
    }

    public int LanguageCount => Generation switch
    {
        6 => 8,
        7 => 10,
        _ => 0,
    };

    public void UpdateTMDescriptionsAllLanguages(ushort[] tmlist, ushort[] hmlist = null)
    {
        var gametextRef = GetGARCReference("gametext");
        if (gametextRef == null)
            return;

        int itemFlavorIdx = GetGameTextIndex(TextName.ItemFlavor);
        int moveFlavorIdx = GetGameTextIndex(TextName.MoveFlavor);

        void ApplyDescriptions(string[] itemDescriptions, string[] moveDescriptions)
        {
            void SetDesc(int itemId, ushort moveId)
            {
                if (itemId >= 0 && itemId < itemDescriptions.Length && moveId < moveDescriptions.Length)
                    itemDescriptions[itemId] = moveDescriptions[moveId];
            }

            for (int i = 0; i < 92 && i < tmlist.Length; i++) // TM01 - TM92
                SetDesc(328 + i, tmlist[i]);
            for (int i = 92; i < 95 && i < tmlist.Length; i++) // TM93 - TM95
                SetDesc(618 + i - 92, tmlist[i]);
            for (int i = 95; i < 100 && i < tmlist.Length; i++) // TM96 - TM100
                SetDesc(690 + i - 95, tmlist[i]);

            if (hmlist != null)
            {
                for (int i = 0; i < 5 && i < hmlist.Length; i++) // HM01 - HM05
                    SetDesc(420 + i, hmlist[i]);
                if (ORAS && hmlist.Length >= 7)
                {
                    SetDesc(425, hmlist[5]); // HM06
                    SetDesc(737, hmlist[6]); // HM07
                }
            }
        }

        int langCount = LanguageCount;
        for (int lang = 0; lang < langCount; lang++)
        {
            if (lang == Language && GARCGameText != null && GameTextStrings != null)
            {
                string[] itemDescriptions = GetText(TextName.ItemFlavor);
                string[] moveDescriptions = GetText(TextName.MoveFlavor);
                ApplyDescriptions(itemDescriptions, moveDescriptions);
                SetText(TextName.ItemFlavor, itemDescriptions);

                byte[][] files = GARCGameText.Files;
                files[itemFlavorIdx] = TextFile.GetBytes(this, itemDescriptions, RemapCharacters);
                GARCGameText.Files = files;
                GARCGameText.Save();
                continue;
            }

            var langRef = gametextRef.GetRelativeGARC(lang, gametextRef.Name);
            string garcPath = Path.Combine(RomFS, langRef.Reference);
            if (!File.Exists(garcPath))
                continue;

            var g = GetGARCByReference(langRef);
            byte[][] filesOther = g.Files;
            string[] itemDescOther = new TextFile(this, filesOther[itemFlavorIdx], RemapCharacters).Lines;
            string[] moveDescOther = new TextFile(this, filesOther[moveFlavorIdx], RemapCharacters).Lines;
            ApplyDescriptions(itemDescOther, moveDescOther);
            filesOther[itemFlavorIdx] = TextFile.GetBytes(this, itemDescOther, RemapCharacters);
            g.Files = filesOther;
            g.Save();
        }
    }

    public string GetGARCFileName(string requestedGARC)
    {
        var garc = GetGARCReference(requestedGARC);
        if (garc.LanguageVariant)
            garc = garc.GetRelativeGARC(Language);

        return garc.Reference;
    }

    public int Language { get; set; }

    public GARCFile GARCPersonal, GARCLearnsets, GARCMoves, GARCGameText;
    public PersonalTable Personal { get; private set; }
    public Learnset[] Learnsets { get; private set; }
    public string[][] GameTextStrings { get; private set; }
    public Move[] Moves { get; private set; }
    public EvolutionSet[] Evolutions { get; private set; }

    public bool XY => Version == GameVersion.XY;
    public bool ORAS => Version is GameVersion.ORAS or GameVersion.ORASDEMO;
    public bool SM => Version is GameVersion.SM or GameVersion.SMDEMO;
    public bool USUM => Version == GameVersion.USUM;
    public string GameKey => XY ? "XY" : ORAS ? "ORAS" : USUM ? "USUM" : SM ? "SM" : Version.ToString();

    public GameVersion ExactVersion
    {
        get
        {
            if (ReferenceEquals(Files, GARCReference.GARCReference_SN)) return GameVersion.SN;
            if (ReferenceEquals(Files, GARCReference.GARCReference_MN)) return GameVersion.MN;
            if (ReferenceEquals(Files, GARCReference.GARCReference_US)) return GameVersion.US;
            if (ReferenceEquals(Files, GARCReference.GARCReference_UM)) return GameVersion.UM;
            return Version;
        }
    }
    public int MaxSpeciesID => XY || ORAS ? Legal.MaxSpeciesID_6 : SM ? Legal.MaxSpeciesID_7_SM : Legal.MaxSpeciesID_7_USUM;
    public int GARCVersion => XY || ORAS ? GARC.VER_4 : GARC.VER_6;

    public int Generation
    {
        get
        {
            if (XY || ORAS)
                return 6;
            if (SM || USUM)
                return 7;
            return -1;
        }
    }

    public bool IsRebuildable(int fileCount)
    {
        return fileCount switch
        {
            FILECOUNT_XY => Version == GameVersion.XY,
            FILECOUNT_ORAS => Version == GameVersion.ORAS,
            FILECOUNT_ORASDEMO => Version == GameVersion.ORASDEMO,
            FILECOUNT_SMDEMO => Version == GameVersion.SMDEMO,
            FILECOUNT_SM => Version == GameVersion.SM,
            FILECOUNT_USUM => Version == GameVersion.USUM,
            _ => false,
        };
    }
}