using UnityEngine;

namespace ModularMovement
{
    // Fits a centered, fixed-size menu card inside its safe-area parent without stretching its contents.
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class HudPanelFit : MonoBehaviour
    {
        [SerializeField, Min(0), Tooltip("Space reserved on each edge in canvas units.")] private float padding=24;
        [SerializeField, Min(0.01f), Tooltip("Largest uniform scale; one preserves the authored desktop size.")] private float maximumScale=1;
        private RectTransform panel;
        private void OnEnable()=>Refresh();
        private void LateUpdate()=>Refresh();
        public void Refresh()
        {
            if(panel==null) panel=GetComponent<RectTransform>();
            var viewport=panel.parent as RectTransform;
            if(viewport==null || panel.rect.width<=0 || panel.rect.height<=0) return;
            float width=Mathf.Max(1,viewport.rect.width-2*Mathf.Max(0,padding));
            float height=Mathf.Max(1,viewport.rect.height-2*Mathf.Max(0,padding));
            float scale=Mathf.Min(Mathf.Max(0.01f,maximumScale),Mathf.Min(width/panel.rect.width,height/panel.rect.height));
            var target=new Vector3(scale,scale,1);
            if(panel.localScale!=target) panel.localScale=target;
            if(panel.anchoredPosition!=Vector2.zero) panel.anchoredPosition=Vector2.zero;
        }
    }
}
