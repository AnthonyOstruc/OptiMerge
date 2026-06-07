using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Attach to a UI Text and set `key` — the component will resolve the locale string
    /// at OnEnable and re-resolve when MergEraLocale.OnLanguageChanged fires. For Text that
    /// is fully procedural (built in code with no Inspector), the call site can just invoke
    /// `MergEraLocale.Get("key")` directly — this component is for marking persistent
    /// in-scene Text instances that should follow the language at runtime.
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public class LocText : MonoBehaviour
    {
        public string key;

        Text txt;

        void Awake() { txt = GetComponent<Text>(); }

        void OnEnable()
        {
            MergEraLocale.OnLanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            MergEraLocale.OnLanguageChanged -= Refresh;
        }

        public void SetKey(string newKey)
        {
            key = newKey;
            Refresh();
        }

        void Refresh()
        {
            if (txt == null) txt = GetComponent<Text>();
            if (txt != null) txt.text = MergEraLocale.Get(key);
        }
    }
}
