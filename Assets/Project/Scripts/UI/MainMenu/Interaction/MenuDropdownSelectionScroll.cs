using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Reveals the chosen row once when a dropdown opens, then leaves scrolling to the player.
    [DisallowMultipleComponent, RequireComponent(typeof(Dropdown))]
    public sealed class MenuDropdownSelectionScroll : MonoBehaviour
    {
        private Transform lastList;
        private GameObject lastSelection;

        private void LateUpdate()
        {
            Transform list = transform.Find("Dropdown List");
            if (list == null || !list.gameObject.activeInHierarchy) { lastList=null; lastSelection=null; return; }
            GameObject current=EventSystem.current!=null ? EventSystem.current.currentSelectedGameObject : null;
            bool opening=list!=lastList;
            if(!opening && current==lastSelection) return;
            lastList = list;
            lastSelection=current;
            ScrollRect scroll = list.GetComponentInChildren<ScrollRect>();
            if (scroll == null || scroll.content == null) return;
            Toggle selected = null;
            foreach (Toggle row in scroll.content.GetComponentsInChildren<Toggle>())
                if (row.isOn) { selected = row; break; }
            if(!opening && current!=null && current.transform.IsChildOf(list)) selected=current.GetComponent<Toggle>();
            if (selected == null) return;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            Bounds content = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, scroll.content);
            Bounds item = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
            float hiddenHeight = content.size.y - viewport.rect.height;
            if (hiddenHeight <= 0) return;
            scroll.StopMovement();
            float shift = opening ? viewport.rect.center.y - item.center.y
                : item.max.y>viewport.rect.yMax ? viewport.rect.yMax-item.max.y
                : item.min.y<viewport.rect.yMin ? viewport.rect.yMin-item.min.y : 0;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - shift / hiddenHeight);
        }
    }
}
