using System;
using System.Collections.Generic;
using KSP.Localization;
using UnityEngine;

[assembly: KSPAssembly("KIUMengzhouCabin", 0, 0, 1)]
[assembly: System.Reflection.AssemblyVersion("0.0.1.0")]
[assembly: System.Reflection.AssemblyTitle("Mengzhou IVA v_beta_0.0.1")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.0.1-beta")]

// The prefab keeps seven seats so pre-beta craft and saves keep their capacity.
// Each instance gets its own INTERNAL reference, including on a docked vessel.
public sealed class ModuleMengzhouCabin : PartModule
{
    [KSPField(isPersistant = true)] public int cabinSeats = 7;
    [KSPField] public string lunarInternal = "KIU_Mengzhou_Lunar";
    [KSPField] public string orbitalInternal = "KIU_Mengzhou_IVA";

    [KSPField(guiActive = true, guiActiveEditor = true, guiName = "#KIU_MZ_Cabin")]
    public string cabinMode = "";

    private bool refreshing;
    private bool watchingEditor;
    private bool editorSyncPending;

    // FreeIVA 0.2.20.2 resolves an INTERNAL back to its part when compiling
    // hatches. Its public GetInfo() registers the prefab's default internal
    // in LOADING. Offer the other layout through that same hook. Only the
    // short-lived AvailablePart copy ever gets a lunar internalConfig.
    public override string GetInfo()
    {
        if (HighLogic.LoadedScene == GameScenes.LOADING && part != null && part.partInfo != null)
        {
            AvailablePart original = part.partInfo;
            ConfigNode primary = original.internalConfig;
            if (primary != null && primary.GetValue("name") == orbitalInternal &&
                !String.IsNullOrEmpty(lunarInternal) && lunarInternal != orbitalInternal)
            {
                foreach (PartModule companion in part.Modules)
                {
                    if (companion == null || companion.GetType().FullName != "FreeIva.ModuleFreeIva") continue;
                    try
                    {
                        part.partInfo = WithInternal(original, lunarInternal);
                        companion.GetInfo();
                        Debug.Log("[KIU/Mengzhou] FreeIVA registration for " + lunarInternal);
                    }
                    finally
                    {
                        part.partInfo = original;
                    }
                    break;
                }
            }
        }
        return Localizer.Format("#KIU_MZ_CabinInfo");
    }

    [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "#KIU_MZ_Change")]
    public void ChangeCabin()
    {
        if (refreshing || (!HighLogic.LoadedSceneIsEditor && !HighLogic.LoadedSceneIsFlight)) return;
        int requested = cabinSeats == 3 ? 7 : 3;
        if (HighLogic.LoadedSceneIsFlight)
        {
            CameraManager camera = CameraManager.Instance;
            if (vessel == null || vessel.packed || !vessel.isActiveVessel || camera == null ||
                camera.currentCameraMode != CameraManager.CameraMode.Flight)
            {
                Message("#KIU_MZ_ExitIVA");
                return;
            }
        }
        if (part.protoModuleCrew.Count > requested || AssignedCount() > requested)
        {
            Message(HighLogic.LoadedSceneIsEditor ? "#KIU_MZ_TooManyEditor" : "#KIU_MZ_TooMany");
            LogCabin("refused: occupied");
            return;
        }
        if (PartLoader.GetInternalPart(Interior(requested)) == null)
        {
            Message("#KIU_MZ_Missing");
            return;
        }

        int previous = cabinSeats;
        refreshing = true;
        try
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                SelectLayout(requested);
                SyncEditorManifest();
                GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
                SyncEditorManifest();
            }
            else
            {
                if (!RebuildCabin(requested, previous)) return;
                part.CheckTransferDialog();
                GameEvents.onVesselCrewWasModified.Fire(vessel);
            }
            MonoUtilities.RefreshPartContextWindow(part);
            LogCabin("after selection");
        }
        finally
        {
            refreshing = false;
        }
    }

    public override void OnLoad(ConfigNode node)
    {
        base.OnLoad(node);
        if (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight)
            SelectLayout(LoadedCapacity());
    }

    public override void OnCopy(PartModule source)
    {
        base.OnCopy(source);
        ModuleMengzhouCabin from = source as ModuleMengzhouCabin;
        if (from != null) SelectLayout(from.cabinSeats);
    }

    public override void OnStart(StartState state)
    {
        base.OnStart(state);
        if (!HighLogic.LoadedSceneIsFlight && !HighLogic.LoadedSceneIsEditor) return;
        int count = LoadedCapacity();
        SelectLayout(count);
        if (HighLogic.LoadedSceneIsEditor)
        {
            GameEvents.onEditorShipCrewModified.Add(EditorCrewChanged);
            GameEvents.onEditorShipModified.Add(EditorShipChanged);
            watchingEditor = true;
            SyncEditorManifest();
        }
    }

    public override void OnStartFinished(StartState state)
    {
        base.OnStartFinished(state);
        if (HighLogic.LoadedSceneIsEditor) SyncEditorManifest();
        if (HighLogic.LoadedSceneIsFlight && part.internalModel != null &&
            part.internalModel.internalName != Interior(cabinSeats))
        {
            int old = part.internalModel.internalName == lunarInternal ? 3 : 7;
            RebuildCabin(LoadedCapacity(), old);
        }
        if (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight) LogCabin("ready");
    }

    private void LogCabin(string phase)
    {
        PartCrewManifest entry = HighLogic.LoadedSceneIsEditor && ShipConstruction.ShipManifest != null
            ? ShipConstruction.ShipManifest.GetPartCrewManifest(part.craftID) : null;
        Debug.Log("[KIU/Mengzhou] " + phase + " " + HighLogic.LoadedScene + " part=" + part.persistentId +
            " capacity=" + part.CrewCapacity + " crew=" + part.protoModuleCrew.Count +
            " manifest=" + (entry == null || entry.partCrew == null ? -1 : entry.partCrew.Length) + " internal=" +
            (part.internalModel == null ? part.InternalModelName : part.internalModel.internalName) +
            " seats=" + (part.internalModel == null ? -1 : part.internalModel.seats.Count) +
            (entry == null ? "" : " assigned=" + AssignedCount() + " vesselAssignments=" + ShipConstruction.ShipManifest.CrewCount));
    }

    private void OnDestroy()
    {
        if (!watchingEditor) return;
        watchingEditor = false;
        GameEvents.onEditorShipCrewModified.Remove(EditorCrewChanged);
        GameEvents.onEditorShipModified.Remove(EditorShipChanged);
    }

    private void EditorShipChanged(ShipConstruct ship)
    {
        if (ship != null && ship.parts.Contains(part)) QueueEditorSync();
    }

    private void EditorCrewChanged(VesselCrewManifest manifest)
    {
        if (manifest == ShipConstruction.ShipManifest) QueueEditorSync();
    }

    private void QueueEditorSync()
    {
        // During a vessel reload the outgoing craft can receive the incoming
        // manifest's event. The two instances may have the same craftID.
        if (!watchingEditor || refreshing || editorSyncPending || !isActiveAndEnabled) return;
        editorSyncPending = true;
        StartCoroutine(SyncCurrentEditorShip());
    }

    private System.Collections.IEnumerator SyncCurrentEditorShip()
    {
        yield return null;
        editorSyncPending = false;
        if (!watchingEditor || refreshing || !HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) yield break;
        ShipConstruct current = EditorLogic.fetch.ship;
        if (current != null && current.parts.Contains(part)) SyncEditorManifest();
    }

    private int AssignedCount()
    {
        if (!HighLogic.LoadedSceneIsEditor || ShipConstruction.ShipManifest == null) return 0;
        PartCrewManifest entry = ShipConstruction.ShipManifest.GetPartCrewManifest(part.craftID);
        return entry == null || entry.partCrew == null ? 0 :
            Array.FindAll(entry.partCrew, name => !string.IsNullOrEmpty(name)).Length;
    }

    private int LoadedCapacity()
    {
        if (cabinSeats != 3 || (part.protoModuleCrew != null && part.protoModuleCrew.Count > 3)) return 7;
        return 3;
    }

    private string Interior(int count)
    {
        return count == 3 ? lunarInternal : orbitalInternal;
    }

    private static void Message(string key)
    {
        ScreenMessages.PostScreenMessage(Localizer.Format(key), 4f, ScreenMessageStyle.UPPER_CENTER);
    }

    private static AvailablePart WithInternal(AvailablePart original, string name)
    {
        var copy = new AvailablePart(original);
        copy.internalConfig = new ConfigNode("INTERNAL");
        copy.internalConfig.AddValue("name", name);
        return copy;
    }

    private void SelectLayout(int count)
    {
        cabinSeats = count == 3 ? 3 : 7;
        part.CrewCapacity = cabinSeats;
        string name = Interior(cabinSeats);
        if (part.partInfo != null && (part.partInfo.internalConfig == null ||
            part.partInfo.internalConfig.GetValue("name") != name))
        {
            part.partInfo = WithInternal(part.partInfo, name);
        }
        part.InternalModelName = name;
        cabinMode = Localizer.Format(cabinSeats == 3 ? "#KIU_MZ_Lunar" : "#KIU_MZ_Orbital");
        if (Events != null && Events.Contains("ChangeCabin"))
            Events["ChangeCabin"].guiName = Localizer.Format(cabinSeats == 3 ? "#KIU_MZ_ToSeven" : "#KIU_MZ_ToThree");
    }

    // The stock editor rebuilds manifests from the part prefab. Resize the
    // specific manifest, preserving assignments and compacting outlying seats.
    private void SyncEditorManifest()
    {
        VesselCrewManifest manifest = ShipConstruction.ShipManifest;
        if (manifest == null || part == null) return;
        PartCrewManifest entry = manifest.GetPartCrewManifest(part.craftID);
        if (entry == null || entry.partCrew == null) return;
        if (entry.partCrew.Length == cabinSeats) return;
        string[] seats = new string[cabinSeats];
        for (int i = 0; i < seats.Length; ++i)
            seats[i] = i < entry.partCrew.Length ? entry.partCrew[i] ?? "" : "";
        bool previous = refreshing;
        refreshing = true;
        try
        {
            // The stock editor auto-fills the seven-place prefab before loading
            // a saved three-place ship. Keep its saved layout. Release only the
            // auto-filled surplus through KSP so its reverse lookup stays valid.
            // ChangeCabin already rejects a manual reduction with >3 assigned.
            for (int i = seats.Length; i < entry.partCrew.Length; ++i)
            {
                if (string.IsNullOrEmpty(entry.partCrew[i])) continue;
                int free = Array.FindIndex(seats, string.IsNullOrEmpty);
                if (free >= 0) seats[free] = entry.partCrew[i];
                else entry.RemoveCrewFromSeat(i);
            }
            entry.partCrew = seats;
            if (KSP.UI.CrewAssignmentDialog.Instance != null)
                KSP.UI.CrewAssignmentDialog.Instance.RefreshCrewLists(manifest, true, true, null);
        }
        finally
        {
            refreshing = previous;
        }
    }

    private bool RebuildCabin(int count, int oldCount)
    {
        bool spawned = part.internalModel != null;
        bool visible = spawned && part.internalModel.gameObject.activeSelf;
        var positions = new Dictionary<ProtoCrewMember, int>();
        foreach (ProtoCrewMember member in part.protoModuleCrew) positions.Add(member, member.seatIdx);
        try
        {
            if (spawned) RemoveInterior();
            SelectLayout(count);
            // Keep all valid assignments before filling holes from a removed row.
            bool[] used = new bool[count];
            var displaced = new List<ProtoCrewMember>();
            foreach (ProtoCrewMember member in part.protoModuleCrew)
            {
                int seat = positions[member];
                if (seat < 0 || seat >= count || used[seat])
                {
                    displaced.Add(member);
                    continue;
                }
                member.seatIdx = seat;
                used[seat] = true;
            }
            foreach (ProtoCrewMember member in displaced)
            {
                int seat = Array.IndexOf(used, false);
                member.seatIdx = seat;
                used[seat] = true;
            }
            if (spawned) SpawnInterior(visible);
            return true;
        }
        catch (Exception error)
        {
            Debug.LogError("[KIU] Mengzhou cabin change failed: " + error);
            if (part.internalModel != null) RemoveInterior();
            SelectLayout(oldCount);
            foreach (var pair in positions) pair.Key.seatIdx = pair.Value;
            if (spawned) SpawnInterior(visible);
            Message("#KIU_MZ_Missing");
            return false;
        }
    }

    private void RemoveInterior()
    {
        part.DespawnIVA();
        // KSP queues the old avatars for Unity's end-of-frame destruction.
        // Stock SpawnCrew reuses a non-null KerbalRef. Detach only this
        // capsule's retired avatar references before spawning fresh ones.
        foreach (ProtoCrewMember member in part.protoModuleCrew)
        {
            member.KerbalRef = null;
            member.seat = null;
        }
        part.internalModel = null;
    }

    private void SpawnInterior(bool active)
    {
        part.SpawnIVA();
        if (part.internalModel == null || part.internalModel.internalName != Interior(cabinSeats) ||
            part.internalModel.seats.Count != cabinSeats)
            throw new InvalidOperationException("Interior seat count does not match cabin capacity.");
        foreach (ProtoCrewMember member in part.protoModuleCrew)
        {
            InternalSeat seat = part.internalModel.seats[member.seatIdx];
            if (member.KerbalRef == null || seat.kerbalRef != member.KerbalRef || seat.crew != member)
                throw new InvalidOperationException("Crew member was not assigned to the new cabin.");
        }
        if (!active && part.protoModuleCrew.Count == 0) part.internalModel.gameObject.SetActive(false);
        // SpawnIVA leaves the new interior hidden. The new portraits register
        // in Kerbal.Start, and the retired crew unregister at the frame boundary.
        // Use the gallery's deferred refresh, just as KSP does on camera changes.
        if (vessel != null && vessel.isActiveVessel && part.protoModuleCrew.Count > 0)
        {
            var gallery = KSP.UI.Screens.Flight.KerbalPortraitGallery.Instance;
            if (gallery != null) gallery.StartRefresh(vessel);
        }
    }
}
