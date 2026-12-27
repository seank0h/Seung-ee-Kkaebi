using UnityEngine;

/// <summary>The About panel of the VR menu: a few pages, with a wisp each for the previous and the next one.</summary>
public class AboutPages : MonoBehaviour
{
    public GameObject[] pages;
    public GameObject previousTag;
    public GameObject nextTag;

    public int Page { get; private set; }

    public void Open()
    {
        gameObject.SetActive(true);
        Show(0);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        previousTag.SetActive(false);
        nextTag.SetActive(false);
    }

    public void Next() => Show(Page + 1);
    public void Previous() => Show(Page - 1);

    private void Show(int page)
    {
        Page = Mathf.Clamp(page, 0, pages.Length - 1);
        for (int i = 0; i < pages.Length; i++)
            pages[i].SetActive(i == Page);
        previousTag.SetActive(Page > 0);
        nextTag.SetActive(Page < pages.Length - 1);
    }
}