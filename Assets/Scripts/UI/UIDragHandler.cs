using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Forwards uGUI drag events to callbacks.
/// Used by runtime-built windows so they can be moved and resized with the mouse.
/// </summary>
public class UIDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<PointerEventData> onDrag;
    public Action<PointerEventData> onEndDrag;

    public void OnBeginDrag(PointerEventData eventData)
    {
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (onDrag != null) onDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (onEndDrag != null) onEndDrag(eventData);
    }
}
