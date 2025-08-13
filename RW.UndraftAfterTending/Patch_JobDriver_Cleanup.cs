using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace UndraftAfterTending
{
    [StaticConstructorOnStartup]
    public static class Patch_UndraftAfterTend
    {
        // Cache the patient per active JobDriver_TendPatient
        private static readonly Dictionary<JobDriver, Pawn> _patientByDriver = new Dictionary<JobDriver, Pawn>();

        static Patch_UndraftAfterTend()
        {
            var harmony = new Harmony("net.S4.undraftaftertend.safehooks");

            var makeNewToils = AccessTools.DeclaredMethod(typeof(JobDriver_TendPatient), "MakeNewToils");
            harmony.Patch(makeNewToils,
                postfix: new HarmonyMethod(typeof(Patch_UndraftAfterTend), nameof(MakeNewToils_Postfix)));

            // Undraft at the end of the job (base JobDriver.Cleanup)
            var cleanup = AccessTools.Method(typeof(JobDriver), nameof(JobDriver.Cleanup));
            harmony.Patch(cleanup,
                postfix: new HarmonyMethod(typeof(Patch_UndraftAfterTend), nameof(Cleanup_Postfix)));
        }

        // Record the patient for this Tend job
        private static void MakeNewToils_Postfix(JobDriver_TendPatient __instance)
        {
            try
            {
                var job = __instance?.job;
                if (job == null || job.def != JobDefOf.TendPatient) return;

                var patient = job.targetA.Thing as Pawn;
                if (patient == null) return;

                _patientByDriver[__instance] = patient;
            }
            catch
            {
                // swallow to avoid job errors
            }
        }

        // When ANY job cleans up, check if it's a tend job we tracked; if so, undraft (with settings)
        private static void Cleanup_Postfix(JobDriver __instance, JobCondition condition)
        {
            try
            {
                // Only care about tend jobs we tracked
                if (!_patientByDriver.TryGetValue(__instance, out var patient))
                    return;

                // Must be TendPatient AND must have actually succeeded
                if (__instance?.job == null || __instance.job.def != JobDefOf.TendPatient || condition != JobCondition.Succeeded)
                    return;

                var settings = UndraftAfterTendingMod.Settings;
                var doctor = __instance.pawn;

                // Determine if hostiles are present
                Map map = doctor?.Map ?? patient?.Map;
                bool hostiles = map != null && GenHostility.AnyHostileActiveThreatToPlayer(map);

                // Doctor: undraft if player-controlled and drafted, unless option says to keep drafted when hostiles
                if (doctor != null &&
                    doctor.Faction == Faction.OfPlayer &&
                    doctor.drafter != null &&
                    doctor.drafter.Drafted)
                {
                    bool keepDoctorDrafted = hostiles && settings != null && settings.KeepDoctorDraftedIfHostiles;
                    if (!keepDoctorDrafted)
                        doctor.drafter.Drafted = false;
                }

                // Patient: only if feature enabled, player-controlled and drafted, and not gated by hostiles-option
                if (settings != null && settings.UndraftPatient &&
                    patient != null &&
                    patient.Faction == Faction.OfPlayer &&
                    patient.drafter != null &&
                    patient.drafter.Drafted)
                {
                    bool keepPatientDrafted = hostiles && settings.KeepPatientDraftedIfHostiles;
                    if (!keepPatientDrafted)
                        patient.drafter.Drafted = false;
                }
            }
            finally
            {
                // Always drop our cache entry to avoid leaks
                _patientByDriver.Remove(__instance);
            }
        }
    }
}