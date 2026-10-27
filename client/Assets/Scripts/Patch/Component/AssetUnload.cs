using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AssetUnload : MonoBehaviour
{
    [SerializeField]
    private List<Image> ImageList = new List<Image>();
    [SerializeField]
    private List<Text> TextList = new List<Text>();

    private void SearchAsset(GameObject parent)
    {
        foreach (Transform item in parent.transform)
        {
            Text tempTxt = item.GetComponent<Text>();
            Image tempImg = item.GetComponent<Image>();

            if (tempTxt != null && tempTxt.font != null)
                TextList.Add(tempTxt);
            if (tempImg != null && tempImg.sprite != null)
                ImageList.Add(tempImg);

            SearchAsset(item.gameObject);
        }
    }

    public void CollectAsset(GameObject parent)
    {
        ImageList.Clear();
        TextList.Clear();

        SearchAsset(parent);
    }

    public void UnloadAsset()
    {
        foreach (var item in ImageList)
            Resources.UnloadAsset(item.sprite.texture);

        foreach (var item in TextList)
            Resources.UnloadAsset(item.font);

        ImageList.Clear();
        TextList.Clear();
    }
}