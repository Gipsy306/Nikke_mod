using System;
using UnityEngine;
using UnityEngine.UI;

namespace Nikke
{
    /// <summary>
    /// Full-screen picture viewer: no window frame, no title, no buttons except a
    /// small X in the top-right. Escape also closes it. Used by items with
    /// ShowImage (business cards, photos).
    /// </summary>
    internal static class ImageViewerWindow
    {
        private static GameObject _root;
        private static RectTransform _imageRect;

        public static void Open(string key, string title)
        {
            if (string.IsNullOrEmpty(key)) return;

            try
            {
                Sprite sprite = CustomUIManager.Instance == null
                    ? null
                    : CustomUIManager.Instance.GetModSprite(Ids.ModId, key, true);

                if (sprite == null)
                {
                    Log.Warn("image viewer: sprite '" + key + "' not found under Textures/Paper/");
                    Toast.Show("找不到这张图：" + key);
                    return;
                }

                Close();

                _root = new GameObject("NikkeImageViewer");
                var canvas = _root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                _root.AddComponent<GraphicRaycaster>();

                var scaler = _root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                var behaviour = _root.AddComponent<ImageViewerOverlay>();
                behaviour.OnEscape = Close;

                BuildImage(sprite);
                BuildCloseButton();
            }
            catch (Exception ex)
            {
                Log.Error("image viewer " + key + ": " + ex);
                Close();
            }
        }

        public static void Close()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
        }

        // ------------------------------------------------------------------

        private static void BuildImage(Sprite sprite)
        {
            // Window-sized card: the artwork itself is the window, not a fullscreen
            // viewer. 310x186 is a quarter of the earlier 620x372 card; the canvas
            // scaler keeps it proportional on other resolutions.
            float aspect = sprite.rect.height <= 0f ? 1f : sprite.rect.width / sprite.rect.height;

            float width = 310f;
            float height = width / aspect;
            if (height > 280f)
            {
                height = 280f;
                width = height * aspect;
            }

            var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<ImageViewerDragHandler>();

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;

            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            _imageRect = rect;
        }

        private static void BuildCloseButton()
        {
            var go = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_imageRect != null ? (Transform)_imageRect : _root.transform, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-6f, -6f);
            rect.sizeDelta = new Vector2(22f, 22f);

            var background = go.GetComponent<Image>();
            background.color = new Color(0.06f, 0.06f, 0.08f, 0.72f);

            var button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(Close);

            // Two bars form the X; no font/TMP dependency.
            AddBar(go.transform, 45f);
            AddBar(go.transform, -45f);
        }

        private static void AddBar(Transform parent, float angle)
        {
            var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(13f, 2f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    /// <summary>
    /// Drags the picture/card window around. Kept inside the screen so it cannot be
    /// thrown out of view; the X button still works because clicks without movement
    /// never reach OnDrag.
    /// </summary>
    public sealed class ImageViewerDragHandler : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler,
        UnityEngine.EventSystems.IDragHandler
    {
        private RectTransform _rect;
        private Canvas _canvas;

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _rect = transform as RectTransform;
            _canvas = GetComponentInParent<Canvas>();
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_rect == null) return;

            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            float scale = _canvas != null && _canvas.scaleFactor > 0.01f ? _canvas.scaleFactor : 1f;

            Vector2 next = _rect.anchoredPosition + eventData.delta / scale;

            RectTransform parent = _rect.parent as RectTransform;
            if (parent != null)
            {
                Vector2 half = parent.rect.size * 0.5f;
                Vector2 own = _rect.rect.size * 0.5f;
                next.x = Mathf.Clamp(next.x, -half.x + own.x * 0.2f, half.x - own.x * 0.2f);
                next.y = Mathf.Clamp(next.y, -half.y + own.y * 0.2f, half.y - own.y * 0.2f);
            }

            _rect.anchoredPosition = next;
        }
    }

    /// <summary>Escape closes the picture viewer.</summary>
    public sealed class ImageViewerOverlay : MonoBehaviour
    {
        public Action OnEscape;

        private void Update()
        {
            if (OnEscape != null && Input.GetKeyDown(KeyCode.Escape)) OnEscape();
        }
    }
}