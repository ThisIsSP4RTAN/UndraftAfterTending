using UnityEngine;
using Verse;

namespace UndraftAfterTending
{
    public class UndraftAfterTendingSettings : ModSettings
    {
        public bool UndraftPatient = false; // default OFF
        public bool KeepDoctorDraftedIfHostiles = false;
        public bool KeepPatientDraftedIfHostiles = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref UndraftPatient, "UAT_undraftPatient", false);
            Scribe_Values.Look(ref KeepDoctorDraftedIfHostiles, "UAT_keepDoctorDraftedIfHostiles", false);
            Scribe_Values.Look(ref KeepPatientDraftedIfHostiles, "UAT_keepPatientDraftedIfHostiles", true);
        }
    }

    public class UndraftAfterTendingMod : Mod
    {
        public static UndraftAfterTendingSettings Settings;

        public UndraftAfterTendingMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<UndraftAfterTendingSettings>();
        }

        public override string SettingsCategory() => "Undraft After Tending";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            if (Settings == null)
                Settings = GetSettings<UndraftAfterTendingSettings>();

            var listing = new Listing_Standard();
            listing.Begin(inRect);

            // Undraft patient toggle
            bool undraftPatient = Settings.UndraftPatient;
            listing.CheckboxLabeled(
                "Undraft patient after tending? Vanilla = False",
                ref undraftPatient,
                "If enabled, when a tend job completes, the tended pawn will be undrafted."
            );
            Settings.UndraftPatient = undraftPatient;

            listing.GapLine();
            listing.Label("Behavior when hostiles are present:");

            // Keep DOCTOR drafted if hostiles
            bool keepDoc = Settings.KeepDoctorDraftedIfHostiles;
            listing.CheckboxLabeled(
                "Keep doctor drafted if hostiles are nearby? Vanilla = True",
                ref keepDoc,
                "If enabled, the tending pawn will remain drafted when enemies are present."
            );
            Settings.KeepDoctorDraftedIfHostiles = keepDoc;

            // Keep PATIENT drafted if hostiles (only show if patient-undraft feature is enabled)
            if (Settings.UndraftPatient)
            {
                bool keepPatient = Settings.KeepPatientDraftedIfHostiles;
                listing.CheckboxLabeled(
                    "Keep patient drafted if hostiles are nearby? Vanilla = True",
                    ref keepPatient,
                    "If enabled, the tended pawn will remain drafted when enemies are present."
                );
                Settings.KeepPatientDraftedIfHostiles = keepPatient;
            }

            listing.End();
        }

        // Optional helper for patches
        public static bool UndraftPatientEnabled
        {
            get
            {
                var mod = LoadedModManager.GetMod<UndraftAfterTendingMod>();
                var s = mod?.GetSettings<UndraftAfterTendingSettings>();
                return s != null && s.UndraftPatient;
            }
        }
    }
}