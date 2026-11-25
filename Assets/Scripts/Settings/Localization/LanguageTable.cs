using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Settings.Localization
{
    [CreateAssetMenu(menuName = "Localization/Language Table")]
    public class LanguageTable : ScriptableObject
    {
        [SerializeField] private LanguageEntry[] _entries;
        [SerializeField] private TMP_FontAsset _headerFont;
        [SerializeField] private TMP_FontAsset _textFont;
        [SerializeField] private TMP_FontAsset _numberFont;

        public TMP_FontAsset HeaderFont => _headerFont;
        public TMP_FontAsset TextFont => _textFont;
        public TMP_FontAsset NumberFont => _numberFont;

        private Dictionary<string, LanguageEntry> _tableDictionary;

        public void Set(IEnumerable<LanguageEntry> entries)
        {
#if UNITY_EDITOR
            _entries = entries.ToArray();
            _tableDictionary = null;
#endif
        }

        public void GenerateDictionary()
        {
            _tableDictionary = _entries.ToDictionary(e => e.Key);
        }

        public string Translate(string key)
        {
            if (string.IsNullOrEmpty(key))
                return key;
            if (_tableDictionary == null)
                GenerateDictionary();
            return _tableDictionary.TryGetValue(key, out LanguageEntry entry) ? entry.Line : key;
        }
    }
}