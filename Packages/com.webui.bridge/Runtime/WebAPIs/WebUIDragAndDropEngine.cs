using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;

namespace WebUIBridge.Runtime.WebAPIs
{
    public class DataTransferJSProxy
    {
        private readonly Dictionary<string, string> _data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string dropEffect { get; set; } = "move";
        public string effectAllowed { get; set; } = "all";

        public void setData(string format, string data)
        {
            if (string.IsNullOrEmpty(format)) return;
            _data[format] = data ?? "";
        }

        public string getData(string format)
        {
            if (string.IsNullOrEmpty(format)) return "";
            return _data.TryGetValue(format, out var val) ? val : "";
        }

        public void clearData(string format = null)
        {
            if (string.IsNullOrEmpty(format))
            {
                _data.Clear();
            }
            else
            {
                _data.Remove(format);
            }
        }
    }

    public static class WebUIDragAndDropEngine
    {
        private static Element? _dragSource;
        private static Element? _currentDropTarget;
        private static DataTransferJSProxy? _currentDataTransfer;
        private static VisualElement? _dragVisualProxy;
        private static bool _isDragging = false;
        private static WebUIEventSystem? _eventSystem;

        public static void AttachDragAndDrop(VisualElement rootVisual, Element domRoot, WebUIEventSystem? eventSystem = null)
        {
            if (rootVisual == null || domRoot == null) return;
            _eventSystem = eventSystem;

            rootVisual.RegisterCallback<PointerDownEvent>(evt =>
            {
                var targetVE = evt.target as VisualElement;
                if (targetVE == null) return;

                Element? domElem = FindDOMElement(domRoot, targetVE);
                if (domElem != null && domElem.HasAttribute("draggable") && domElem.GetAttribute("draggable").Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    _dragSource = domElem;
                    _currentDataTransfer = new DataTransferJSProxy();
                    _isDragging = false;
                }
            });

            rootVisual.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (_dragSource == null) return;

                if (!_isDragging)
                {
                    _isDragging = true;
                    DispatchDOMEvent("dragstart", _dragSource, _currentDataTransfer);
                    CreateDragVisualOverlay(rootVisual, evt.position);
                }

                if (_isDragging)
                {
                    DispatchDOMEvent("drag", _dragSource, _currentDataTransfer);

                    if (_dragVisualProxy != null)
                    {
                        _dragVisualProxy.style.left = evt.position.x - 20;
                        _dragVisualProxy.style.top = evt.position.y - 15;
                    }

                    var hoveredVE = rootVisual.panel?.Pick(evt.position);
                    Element? hoveredDOM = hoveredVE != null ? FindDOMElement(domRoot, hoveredVE) : null;

                    if (hoveredDOM != _currentDropTarget)
                    {
                        if (_currentDropTarget != null)
                        {
                            DispatchDOMEvent("dragleave", _currentDropTarget, _currentDataTransfer);
                        }
                        _currentDropTarget = hoveredDOM;
                        if (_currentDropTarget != null)
                        {
                            DispatchDOMEvent("dragenter", _currentDropTarget, _currentDataTransfer);
                        }
                    }

                    if (_currentDropTarget != null)
                    {
                        DispatchDOMEvent("dragover", _currentDropTarget, _currentDataTransfer);
                    }
                }
            });

            rootVisual.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (_dragSource != null)
                {
                    if (_isDragging)
                    {
                        var hoveredVE = rootVisual.panel?.Pick(evt.position);
                        Element? dropDOM = (hoveredVE != null ? FindDOMElement(domRoot, hoveredVE) : null) ?? _currentDropTarget;

                        if (dropDOM != null)
                        {
                            DispatchDOMEvent("drop", dropDOM, _currentDataTransfer);
                        }

                        DispatchDOMEvent("dragend", _dragSource, _currentDataTransfer);
                    }

                    RemoveDragVisualOverlay();
                    _dragSource = null;
                    _currentDropTarget = null;
                    _currentDataTransfer = null;
                    _isDragging = false;
                }
            });
        }

        private static void DispatchDOMEvent(string type, Element target, DataTransferJSProxy? dataTransfer)
        {
            if (target == null) return;
            var evt = new DOMEvent(type, target) { DataTransfer = dataTransfer };
            _eventSystem?.DispatchEvent(evt);
        }

        private static Element? FindDOMElement(Element current, VisualElement targetVE)
        {
            if (current == null || targetVE == null) return null;

            if (current.BoundVisualElement is VisualElement boundVE)
            {
                if (boundVE == targetVE || boundVE.Contains(targetVE))
                {
                    foreach (var child in current.ChildNodes)
                    {
                        if (child is Element childElem)
                        {
                            var deeperMatch = FindDOMElement(childElem, targetVE);
                            if (deeperMatch != null) return deeperMatch;
                        }
                    }
                    return current;
                }
            }

            foreach (var child in current.ChildNodes)
            {
                if (child is Element elem)
                {
                    var found = FindDOMElement(elem, targetVE);
                    if (found != null) return found;
                }
            }
            return null;
        }

        private static void CreateDragVisualOverlay(VisualElement root, Vector2 pos)
        {
            RemoveDragVisualOverlay();

            _dragVisualProxy = new Label("📦 Dragging...");
            _dragVisualProxy.style.position = Position.Absolute;
            _dragVisualProxy.style.left = pos.x - 20;
            _dragVisualProxy.style.top = pos.y - 15;
            _dragVisualProxy.style.backgroundColor = new Color(0.22f, 0.74f, 0.97f, 0.85f);
            _dragVisualProxy.style.color = Color.white;
            _dragVisualProxy.style.paddingLeft = 8;
            _dragVisualProxy.style.paddingRight = 8;
            _dragVisualProxy.style.paddingTop = 4;
            _dragVisualProxy.style.paddingBottom = 4;
            _dragVisualProxy.style.borderTopLeftRadius = 4;
            _dragVisualProxy.style.borderTopRightRadius = 4;
            _dragVisualProxy.style.borderBottomLeftRadius = 4;
            _dragVisualProxy.style.borderBottomRightRadius = 4;
            _dragVisualProxy.pickingMode = PickingMode.Ignore;

            root.Add(_dragVisualProxy);
        }

        private static void RemoveDragVisualOverlay()
        {
            if (_dragVisualProxy != null)
            {
                _dragVisualProxy.RemoveFromHierarchy();
                _dragVisualProxy = null;
            }
        }
    }
}
