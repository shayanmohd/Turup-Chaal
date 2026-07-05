using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TurupChaal.Core;

namespace TurupChaal.UI
{
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(Image))]
    public sealed class CardVisual : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image faceImage;
        [SerializeField] private Image highlightImage;

        private RectTransform rectTransform;
        private Vector2 targetAnchored;
        private Vector3 targetScale = Vector3.one;
        private Quaternion targetRotation = Quaternion.identity;
        private bool animating;
        private float lerpSpeed = 14f;
        private bool interactable;
        private bool faceUp = true;

        public Card Card { get; private set; }
        public int OwnerSeat { get; private set; }
        public event Action<CardVisual> Clicked;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (faceImage == null) faceImage = GetComponent<Image>();
            if (highlightImage == null)
            {
                Transform highlightTransform = transform.Find("Highlight");
                if (highlightTransform != null) highlightImage = highlightTransform.GetComponent<Image>();
            }
            if (highlightImage != null) highlightImage.gameObject.SetActive(false);
        }

        public void Bind(Card card, Sprite faceSprite, Sprite backSprite, bool showFace, int ownerSeat)
        {
            Card = card;
            OwnerSeat = ownerSeat;
            faceUp = showFace;
            if (faceImage != null) faceImage.sprite = showFace ? faceSprite : backSprite;
        }

        public void SetTargetTransform(Vector2 anchoredPosition, Vector3 scale, Quaternion rotation, bool snap)
        {
            targetAnchored = anchoredPosition;
            targetScale = scale;
            targetRotation = rotation;
            if (snap)
            {
                if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
                rectTransform.anchoredPosition = anchoredPosition;
                rectTransform.localScale = scale;
                rectTransform.localRotation = rotation;
                animating = false;
                return;
            }
            animating = true;
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
            if (!value) ShowHighlight(false);
        }

        public void ShowHighlight(bool value)
        {
            if (highlightImage != null) highlightImage.gameObject.SetActive(value);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!interactable) return;
            Clicked?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!interactable) return;
            ShowHighlight(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ShowHighlight(false);
        }

        private void Update()
        {
            if (!animating) return;
            if (rectTransform == null) return;
            float t = Time.deltaTime * lerpSpeed;
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetAnchored, t);
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScale, t);
            rectTransform.localRotation = Quaternion.Slerp(rectTransform.localRotation, targetRotation, t);

            if ((rectTransform.anchoredPosition - targetAnchored).sqrMagnitude < 0.05f)
            {
                rectTransform.anchoredPosition = targetAnchored;
                rectTransform.localScale = targetScale;
                rectTransform.localRotation = targetRotation;
                animating = false;
            }
        }
    }
}
