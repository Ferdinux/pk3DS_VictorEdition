using System;
using System.Collections.Generic;
using System.Linq;

using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public class Wild7Randomizer
{
    public SpeciesRandomizer RandSpec { private get; set; }
    public FormRandomizer RandForm { private get; set; }
    public GameConfig Config { private get; set; }
    public WildEncounterEnhancementEngine Engine { private get; set; }
    public WildRandomizerOptions Options { private get; set; } = new();

    public int TableRandomizationOption { private get; set; }
    public decimal LevelAmplifier { private get; set; }
    public bool ModifyLevel { private get; set; }
    public bool DeferFirstEncounterSync { get; set; }
    public int PendingRoute1PikipekSpecies { get; private set; }
    public int PendingRoute1PikipekForm { get; private set; }

    private void RandomizeTable7(EncounterTable Table, int slotStart, int slotStop, string areaKey, string routeKey)
    {
        int end = slotStop < 0 ? Table.Encounter7s.Length : slotStop;
        int slotLevel = Math.Clamp((Table.MinLevel + Table.MaxLevel) / 2, 1, 100);
        for (int s = slotStart; s < end; s++)
        {
            var EncounterSet = Table.Encounter7s[s];
            foreach (var enc in EncounterSet.Where(enc => enc.Species != 0))
            {
                int sp = Engine != null
                    ? Engine.PickSpecies((int)enc.Species, slotLevel, areaKey, routeKey)
                    : RandSpec.GetRandomSpecies((int)enc.Species);
                enc.Species = (uint)sp;
                enc.Forme = (uint)RandForm.GetRandomForme(sp);
            }
        }
    }

    private static void CopyRandomizedSlots(EncounterTable source, EncounterTable target, int slotStart, int slotStop)
    {
        int end = slotStop < 0 ? Math.Min(source.Encounter7s.Length, target.Encounter7s.Length) : Math.Min(slotStop, Math.Min(source.Encounter7s.Length, target.Encounter7s.Length));
        for (int s = slotStart; s < end; s++)
        {
            var srcSet = source.Encounter7s[s];
            var dstSet = target.Encounter7s[s];
            int count = Math.Min(srcSet.Length, dstSet.Length);
            for (int j = 0; j < count; j++)
            {
                if (dstSet[j].Species == 0 || srcSet[j].Species == 0)
                    continue;
                dstSet[j].Species = srcSet[j].Species;
                dstSet[j].Forme = srcSet[j].Forme;
            }
        }
    }

    public void Execute(IEnumerable<Area7> Areas, LazyGARCFile encdata)
    {
        GetTableRandSettings((RandOption)TableRandomizationOption, out int slotStart, out int slotStop, out bool copy);
        var opts = Options ?? new WildRandomizerOptions();
        int route1PikipekSpecies = 0;
        int route1PikipekForm = 0;

        foreach (var Map in Areas)
        {
            string routeKey = Map.Name ?? $"Area{Map.FileNumber}";
            for (int t = 0; t < Map.Tables.Count; t += 2)
            {
                var dayTable = Map.Tables[t];
                EncounterTable nightTable = t + 1 < Map.Tables.Count ? Map.Tables[t + 1] : null;

                int trackedPikipekSlot = -1;
                if (slotStart == 0 && Map.FileNumber == 9 && t == 0)
                {
                    var slots = dayTable.Encounter7s[0];
                    trackedPikipekSlot = Array.FindIndex(slots, e => e.Species == WildEncounterEnhancementEngine.PikipekSpeciesId);
                    if (trackedPikipekSlot < 0)
                        trackedPikipekSlot = Array.FindIndex(slots, e => e.Species != 0);
                }

                if (ModifyLevel)
                {
                    dayTable.MinLevel = Randomizer.GetModifiedLevel(dayTable.MinLevel, LevelAmplifier);
                    dayTable.MaxLevel = Randomizer.GetModifiedLevel(dayTable.MaxLevel, LevelAmplifier);
                }

                RandomizeTable7(dayTable, slotStart, slotStop, $"{Map.FileNumber}:{t / 2}:Day", routeKey);
                if (copy)
                    dayTable.CopySlotsToSOS();
                dayTable.Write();

                if (trackedPikipekSlot >= 0)
                {
                    var replaced = dayTable.Encounter7s[0][trackedPikipekSlot];
                    route1PikipekSpecies = (int)replaced.Species;
                    route1PikipekForm = (int)replaced.Forme;
                }

                if (nightTable != null)
                {
                    if (ModifyLevel)
                    {
                        nightTable.MinLevel = Randomizer.GetModifiedLevel(nightTable.MinLevel, LevelAmplifier);
                        nightTable.MaxLevel = Randomizer.GetModifiedLevel(nightTable.MaxLevel, LevelAmplifier);
                    }

                    if (!opts.SeparateDayNight)
                        CopyRandomizedSlots(dayTable, nightTable, slotStart, slotStop);
                    else
                        RandomizeTable7(nightTable, slotStart, slotStop, $"{Map.FileNumber}:{t / 2}:Night", routeKey);

                    if (copy)
                        nightTable.CopySlotsToSOS();
                    nightTable.Write();
                }
            }
            encdata[Map.FileNumber] = Area7.GetDayNightTableBinary(Map.Tables);
        }

        PendingRoute1PikipekSpecies = route1PikipekSpecies;
        PendingRoute1PikipekForm = route1PikipekForm;
        if (!DeferFirstEncounterSync && opts.SyncFirstFixedEncounter && route1PikipekSpecies > 0 && Config != null)
            WildEncounterEnhancementEngine.SyncGen7Route1Pikipek(Config, route1PikipekSpecies, route1PikipekForm);
    }

    private static void GetTableRandSettings(RandOption option, out int slotStart, out int slotStop, out bool copy)
    {
        copy = false;
        switch (option)
        {
            default: // All
                slotStart = 0;
                slotStop = -1;
                break;
            case RandOption.Regular_Only:
                slotStart = 0;
                slotStop = 1;
                break;
            case RandOption.SOS_Only:
                slotStart = 1;
                slotStop = -1;
                break;
            case RandOption.Regular_CopySOS:
                slotStart = 0;
                slotStop = 1;
                copy = true;
                break;
        }
    }

    private enum RandOption
    {
        All = 0,
        Regular_Only = 1,
        SOS_Only = 2,
        Regular_CopySOS = 3,
    }
}
