using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TurupChaal.UI
{
    public sealed class CardVisualPool : MonoBehaviour
    {
        [SerializeField] private RectTransform poolParent;
        [SerializeField] private int prewarmCount = 60;
        [SerializeField] private Vector2 cardSize = new Vector2(120, 180);

        private readonly Stack<CardVisual> pool = new Stack<CardVisual>(64);

        private void Awake()
        {
            if (poolParent == null) poolParent = (RectTransform)transform;
            for (int i = 0; i < prewarmCount; i++)
            {
                CardVisual instance = CreateInstance();
                instance.gameObject.SetActive(false);
                pool.Push(instance);
            }
        }

        public CardVisual Rent(RectTransform parent)
        {
            CardVisual instance = pool.Count > 0 ? pool.Pop() : CreateInstance();
            instance.transform.SetParent(parent != null ? parent : poolParent, false);
            instance.gameObject.SetActive(true);
            instance.ShowHighlight(false);
            instance.SetInteractable(false);
            return instance;
        }

        public void Return(CardVisual cardVisual)
        {
            if (cardVisual == null) return;
            cardVisual.SetInteractable(false);
            cardVisual.ShowHighlight(false);
            cardVisual.gameObject.SetActive(false);
            cardVisual.transform.SetParent(poolParent, false);
            pool.Push(cardVisual);
        }

        private CardVisual CreateInstance()
        {
            GameObject go = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(poolParent, false);
            rt.sizeDelta = cardSize;

            Image faceImg = go.GetComponent<Image>();
            faceImg.preserveAspect = true;
            faceImg.raycastTarget = true;

            GameObject highlightGo = new GameObject("Highlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform hrt = (RectTransform)highlightGo.transform;
            hrt.SetParent(rt, false);
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-6, -6);
            hrt.offsetMax = new Vector2(6, 6);
            Image hImg = highlightGo.GetComponent<Image>();
            hImg.color = new Color(1f, 0.85f, 0.25f, 0.7f);
            hImg.raycastTarget = false;
            highlightGo.transform.SetSiblingIndex(0);

            CardVisual visual = go.AddComponent<CardVisual>();
            return visual;
        }
    }
}
