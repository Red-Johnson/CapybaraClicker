using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

// 이미지 주소를 받아 비율을 지키며 보여 주는 아이콘
[RequireComponent(typeof(RawImage))]
[RequireComponent(typeof(AspectRatioFitter))]
public class UI_DeadlockIcon : MonoBehaviour
{
    private RawImage _image;
    private AspectRatioFitter _fitter;
    private string _currentUrl;

    private void Awake()
    {
        // 같은 오브젝트의 이미지와 비율 맞춤 컴포넌트를 찾아 둔다
        _image = GetComponent<RawImage>();
        _fitter = GetComponent<AspectRatioFitter>();
    }

    // 주소의 이미지를 받아 보여 준다. 받는 동안에는 아이콘을 숨긴다
    public void SetUrl(string url)
    {
        _currentUrl = url;
        _image.enabled = false;
        LoadAsync(url).Forget();
    }

    private async UniTaskVoid LoadAsync(string url)
    {
        // 1. 이미지를 받는다. 오브젝트가 사라지면 그만둔다
        Texture2D texture;

        try
        {
            texture = await DeadlockApiClient.LoadTextureAsync(url, this.GetCancellationTokenOnDestroy());
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // 2. 받는 사이 다른 주소로 바뀌었거나 받지 못했으면 그대로 둔다
        if (texture == null || url != _currentUrl)
        {
            return;
        }

        // 3. 이미지의 가로세로 비율에 맞춰 보여 준다
        _image.texture = texture;
        _fitter.aspectRatio = (float)texture.width / texture.height;
        _image.enabled = true;
    }
}
