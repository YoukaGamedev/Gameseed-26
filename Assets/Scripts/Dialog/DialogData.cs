using UnityEngine;

/// <summary>
/// DialogData - ScriptableObject asset berisi semua baris dialog.
/// Buat via: Assets → Create → Game → Dialog Data
///
/// CARA PAKAI:
///   1. Klik kanan di Project window → Create → Game → Dialog Data
///   2. Isi Lines di Inspector
///   3. Drag ke InteractableObject.Dialog atau DialogZone.Dialog
/// </summary>
[CreateAssetMenu(fileName = "NewDialog", menuName = "Game/Dialog Data")]
public class DialogData : ScriptableObject
{
    [System.Serializable]
    public class DialogLine
    {
        [Tooltip("Nama karakter yang berbicara. Kosongkan untuk narasi.")]
        public string SpeakerName;

        [Tooltip("Foto/portrait karakter (optional).")]
        public Sprite SpeakerPortrait;

        [TextArea(2, 6)]
        public string Text;

        [Tooltip("Jeda antar karakter saat typewriter effect (detik).")]
        public float  TypewriterSpeed = 0.04f;

        [Tooltip("Berapa lama dialog ditampilkan sebelum auto-next (0 = tunggu input).")]
        public float  AutoAdvanceDelay = 0f;

        [Tooltip("Audio yang diputar saat baris ini mulai.")]
        public AudioClip VoiceClip;

        [Tooltip("Kunci animasi yang di-trigger pada NPC (optional).")]
        public string AnimatorTrigger;
    }

    [Header("Dialog Lines")]
    public DialogLine[] Lines;

    [Header("Settings")]
    [Tooltip("Musik khusus saat dialog ini berlangsung (optional).")]
    public AudioClip BackgroundMusic;
    [Tooltip("Lock player movement saat dialog berlangsung?")]
    public bool LockPlayer = true;
}
