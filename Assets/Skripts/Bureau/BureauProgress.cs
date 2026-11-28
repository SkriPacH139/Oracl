using System;
using UnityEngine;

namespace OracleBureau
{
    internal enum BureauMode { None, Archive, Oracle }

    [Serializable]
    internal sealed class BureauProgress
    {
        public const int CasesPerShift = 4;
        private const string ArchiveKey = "OracleBureau.Shift.v2";
        private const string OracleKey = "OracleBureau.Oracle.v2";

        [SerializeField] public int Index;
        [SerializeField] public string Draft;
        [SerializeField] public bool HasEditedDraft;
        [SerializeField] public int Cleared;
        [SerializeField] public int Gold;
        [SerializeField] public string LastOutcome;
        [SerializeField] public int ArchiveStart;
        [SerializeField] public int Seed;
        [SerializeField] public BureauCase[] Generated;

        internal static string StorageKey(BureauMode mode, string prefix) =>
            prefix + (mode == BureauMode.Oracle ? OracleKey : ArchiveKey);

        public static BureauProgress Load(BureauMode mode, string prefix)
        {
            try
            {
                var saved = JsonUtility.FromJson<BureauProgress>(PlayerPrefs.GetString(StorageKey(mode, prefix)));
                if (saved != null && saved.Index >= 0 && saved.Index <= CasesPerShift &&
                    saved.Cleared >= 0 && saved.Cleared <= saved.Index && saved.Gold >= 0 &&
                    (saved.Draft == null || saved.Draft.Length <= BureauAudit.MaxDraftLength) &&
                    saved.ArchiveStart >= 0 && saved.ArchiveStart < BureauCase.Archive.Length &&
                    (mode != BureauMode.Oracle || saved.Seed > 0 && saved.Generated?.Length == CasesPerShift)) return saved;
            }
            catch (ArgumentException)
            {
                // A corrupt preference starts a fresh shift.
            }
            return New(mode);
        }

        public static BureauProgress New(BureauMode mode, int archiveStart = 0) => new BureauProgress
        {
            ArchiveStart = archiveStart,
            Seed = mode == BureauMode.Oracle ? UnityEngine.Random.Range(1, int.MaxValue) : 0,
            Generated = mode == BureauMode.Oracle ? new BureauCase[CasesPerShift] : null
        };

        public void Save(BureauMode mode, string prefix)
        {
            PlayerPrefs.SetString(StorageKey(mode, prefix), JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
