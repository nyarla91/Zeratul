using TMPro;
using UnityEngine;
using Zenject;

namespace Settings.Localization
{
    public class TranslatedFont : MonoBehaviour
    {
        [SerializeField] private Localizer _localizer;
        [SerializeField] private TMP_Text _tmp;
        [SerializeField] private FontType _fontType;

        [Inject] private ISettingsReadService Settings { get; set; }
        
        private void Awake()
        {
            Settings.ConfigChanged += Translate;
            Translate();
        }

        private void Translate()
        {
            if (_tmp)
                _tmp.font = _localizer.GetFont(_fontType);
        }

        private void OnDestroy()
        {
            Settings.ConfigChanged -= Translate;
        }

        private void OnValidate()
        {
            Translate();
        }
    }

    public enum FontType
    {
        Header,
        Text,
        Number
    }
}