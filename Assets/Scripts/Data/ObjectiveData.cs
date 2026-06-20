using System;

/// <summary>
/// ObjectiveData - struktur data satu objective.
/// Dipakai oleh ObjectiveSystem dan dilempar lewat GameEvents.
/// </summary>
[Serializable]
public class ObjectiveData
{
    public string Id;          // identifier unik, misal "go_to_ice_cream_stall"
    public string Description; // teks yang tampil di HUD, misal "Pergi ke kedai es krim"
    public bool   IsCompleted;

    public ObjectiveData(string id, string description)
    {
        Id          = id;
        Description = description;
        IsCompleted = false;
    }
}