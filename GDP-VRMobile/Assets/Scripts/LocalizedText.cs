using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows one of two texts, depending on <see cref="GameLanguage"/>.</summary>
[RequireComponent(typeof(Text))]
public class LocalizedText : MonoBehaviour
{
    [TextArea] public string english;
    [TextArea] public string korean;
    [Tooltip("The game's own fonts have no Korean letters.")]
    public Font englishFont;
    public Font koreanFont;

    private void OnEnable()
    {
        GameLanguage.Changed += Apply;
        Apply();
    }

    private void OnDisable() => GameLanguage.Changed -= Apply;

    /// <summary>Replaces both texts.</summary>
    public void Set(string newEnglish, string newKorean)
    {
        english = newEnglish;
        korean = newKorean;
        Apply();
    }

    private void Apply() => Show(GameLanguage.IsKorean);

    public void Show(bool inKorean)
    {
        var text = GetComponent<Text>();
        text.font = inKorean ? koreanFont : englishFont;
        text.text = inKorean ? korean : english;
    }
}
