using UnityEngine;

/// <summary>
/// SceneEntryPoint - Letakkan di scene tujuan untuk posisikan player
/// ke SpawnPoint yang diminta oleh HouseEntranceTrigger.
///
/// SETUP DI SCENE TUJUAN:
///   - Attach ke empty GameObject "SceneEntryPoint"
///   - Buat beberapa empty GameObject sebagai SpawnPoints (anak dari SceneEntryPoint atau bebas)
///   - Assign ke array SpawnPoints di Inspector
///   - Beri nama SpawnPoint sesuai yang diisi di HouseEntranceTrigger.SpawnPointName
///
/// CARA KERJA:
///   - Saat scene dimuat, Start() cek RequestedSpawnPoint (static)
///   - Cari SpawnPoint dengan nama yang cocok
///   - Pindahkan Player ke sana
///   - Reset RequestedSpawnPoint ke ""
/// </summary>
public class SceneEntryPoint : MonoBehaviour
{
    [Header("Spawn Points")]
    [Tooltip("Array semua spawn point di scene ini.")]
    public Transform[] SpawnPoints;

    [Header("Default Spawn")]
    [Tooltip("Spawn point default kalau tidak ada yang cocok.")]
    public Transform DefaultSpawn;

    // Static — dikirim dari scene sebelumnya lewat HouseEntranceTrigger
    public static string RequestedSpawnPoint = "";

    void Start()
    {
        PositionPlayer();
    }

    private void PositionPlayer()
    {
        // Cari player
        var player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[SceneEntryPoint] Player dengan tag 'Player' tidak ditemukan!");
            return;
        }

        Transform spawnTarget = null;

        // Cari SpawnPoint yang namanya cocok
        if (!string.IsNullOrEmpty(RequestedSpawnPoint) && SpawnPoints != null)
        {
            foreach (var sp in SpawnPoints)
            {
                if (sp != null && sp.name == RequestedSpawnPoint)
                {
                    spawnTarget = sp;
                    break;
                }
            }
        }

        // Fallback ke default
        if (spawnTarget == null)
            spawnTarget = DefaultSpawn;

        // Pindahkan player
        if (spawnTarget != null)
        {
            // Matikan CC dulu supaya tidak konflik saat teleport
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            player.transform.position = spawnTarget.position;
            player.transform.rotation = spawnTarget.rotation;

            if (cc != null) cc.enabled = true;

            Debug.Log($"[SceneEntryPoint] Player dipindah ke '{spawnTarget.name}' " +
                      $"@ {spawnTarget.position}");
        }
        else
        {
            Debug.LogWarning("[SceneEntryPoint] Tidak ada SpawnPoint yang cocok dan DefaultSpawn tidak diset!");
        }

        // Reset untuk scene berikutnya
        RequestedSpawnPoint = "";
    }

    void OnDrawGizmos()
    {
        if (SpawnPoints == null) return;
        foreach (var sp in SpawnPoints)
        {
            if (sp == null) continue;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(sp.position, 0.3f);
            Gizmos.DrawRay(sp.position, sp.forward * 1f);
        }
        if (DefaultSpawn != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(DefaultSpawn.position, 0.4f);
        }
    }
}