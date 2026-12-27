using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Forwards uGUI drag events to callbacks.
/// Used by runtime-built windows so they can be moved and resized with the mouse.
/// Drags that start on a button are ignored, so clicking a button never shifts the window.
/// </summary>
public class UIDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<PointerEventData> onDrag;
    public Action<PointerEventData> onEndDrag;

    private bool blocked;

    public void OnBeginDrag(PointerEventData eventData)
    {
        blocked = eventData != null &&
                  eventData.pointerPress != null &&
                  eventData.pointerPress.GetComponentInParent<Selectable>() != null;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (blocked) return;
        if (onDrag != null) onDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!blocked && onEndDrag != null) onEndDrag(eventData);
        blocked = false;
    }
}
