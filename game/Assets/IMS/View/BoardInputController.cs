using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class BoardInputSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler
    {
        private BoardInputController _controller;

        public void Init(BoardInputController controller)
        {
            _controller = controller;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_controller != null)
            {
                _controller.HandlePointerDown(eventData.pointerId, eventData.position);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_controller != null)
            {
                _controller.HandlePointerMove(eventData.pointerId, eventData.position);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_controller != null)
            {
                _controller.HandlePointerMove(eventData.pointerId, eventData.position);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_controller != null)
            {
                _controller.HandlePointerUp(eventData.pointerId, eventData.position);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_controller != null)
            {
                _controller.HandlePointerUp(eventData.pointerId, eventData.position);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (_controller != null)
            {
                _controller.HandleApplicationFocus(hasFocus);
            }
        }
    }

    public sealed class BoardInputController
    {
        public const int NoPointer = int.MinValue;
        public const float DragThresholdPixels = 16f;
        public const float FingerGhostOffsetDp = 42f;
        public const float HoldInspectSeconds = 0.35f;

        private readonly BoardView3D _board;
        private readonly Func<GameSession> _getSession;
        private readonly Func<bool> _isBlockedByModal;
        private readonly Func<float> _getCanvasScale;
        private readonly Action<DraftResult, CellRef, CellRef> _onDraftMoveCompleted;
        private readonly Action _onAnyUserInteraction;

        private int _activePointerId = NoPointer;
        private bool _hasSquadOnDown;
        private bool _isDragging;
        private CellRef _downCell;
        private Vector2 _downScreenPos;
        private CellRef? _selectedCell;
        private float _holdElapsed;
        private int _holdCandidateUnitId = -1;
        private int? _inspectedUnitId;

        public bool IsDragging { get { return _isDragging; } }
        public int ActivePointerId { get { return _activePointerId; } }
        public CellRef? SelectedCell { get { return _selectedCell; } }
        public int? InspectedUnitId { get { return _inspectedUnitId; } }
        public Vector2 DownScreenPos { get { return _downScreenPos; } }

        public void SetInspectedUnitForTour(int? unitId)
        {
            _inspectedUnitId = unitId;
        }

        public void TickHold(float dt)
        {
            if (_activePointerId == NoPointer || _isDragging || _holdCandidateUnitId < 0)
            {
                return;
            }
            _holdElapsed += dt;
            if (_holdElapsed >= HoldInspectSeconds)
            {
                _inspectedUnitId = _holdCandidateUnitId;
            }
        }

        public BoardInputController(
            BoardView3D board,
            Func<GameSession> getSession,
            Func<bool> isBlockedByModal,
            Func<float> getCanvasScale,
            Action<DraftResult, CellRef, CellRef> onDraftMoveCompleted,
            Action onAnyUserInteraction)
        {
            _board = board;
            _getSession = getSession;
            _isBlockedByModal = isBlockedByModal;
            _getCanvasScale = getCanvasScale;
            _onDraftMoveCompleted = onDraftMoveCompleted;
            _onAnyUserInteraction = onAnyUserInteraction;
        }

        public void ClearSelection()
        {
            _selectedCell = null;
            CancelActivePointer();
            GameSession session = _getSession();
            if (session != null && session.CurrentNode != null)
            {
                _board.ResetPlayerHighlights(session.CurrentNode);
            }
        }

        public void HandleApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _activePointerId != NoPointer)
            {
                HandlePointerCancel(_activePointerId);
            }
        }

        public void HandlePointerDown(int pointerId, Vector2 screenPos)
        {
            if (_isBlockedByModal != null && _isBlockedByModal())
            {
                return;
            }
            // Second finger never breaks an active drag.
            if (_activePointerId != NoPointer && pointerId != _activePointerId)
            {
                return;
            }

            GameSession session = _getSession();
            if (session == null)
            {
                return;
            }

            // Allow touch-and-hold inspection of any unit in Scout, Draft, or Battle.
            int hitUnitId;
            bool hitAnyUnit = _board.ScreenPointToUnitId(screenPos, out hitUnitId);
            _holdElapsed = 0f;
            _holdCandidateUnitId = hitAnyUnit ? hitUnitId : -1;

            if (session.State != GameState.Draft || session.CurrentDraft == null)
            {
                if (hitAnyUnit)
                {
                    _activePointerId = pointerId;
                    _downScreenPos = screenPos;
                    _isDragging = false;
                    _hasSquadOnDown = false;
                }
                return;
            }

            CellRef cell;
            if (!_board.ScreenPointToCell(screenPos, out cell))
            {
                if (hitAnyUnit)
                {
                    _activePointerId = pointerId;
                    _downScreenPos = screenPos;
                    _isDragging = false;
                    _hasSquadOnDown = false;
                }
                return;
            }

            _onAnyUserInteraction?.Invoke();
            DraftSquad squad = session.CurrentDraft.GetSquadAt(cell);

            _activePointerId = pointerId;
            _downCell = cell;
            _downScreenPos = screenPos;
            _isDragging = false;
            // Drags start only on a squad.
            _hasSquadOnDown = squad != null;
            if (squad != null)
            {
                _holdCandidateUnitId = squad.Id;
            }
        }

        public void HandlePointerMove(int pointerId, Vector2 screenPos)
        {
            if (_activePointerId == NoPointer || pointerId != _activePointerId)
            {
                return;
            }
            // Once a press has become a hold it stays one: no drag, and the release does nothing.
            if (_inspectedUnitId.HasValue)
            {
                return;
            }
            if (!_hasSquadOnDown)
            {
                float moveScale = _getCanvasScale != null ? Mathf.Max(0.5f, _getCanvasScale()) : 1f;
                if ((screenPos - _downScreenPos).magnitude >= Mathf.Max(DragThresholdPixels, 10f * moveScale))
                {
                    _holdCandidateUnitId = -1;
                }
                return;
            }
            if (_isBlockedByModal != null && _isBlockedByModal())
            {
                HandlePointerCancel(pointerId);
                return;
            }

            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft || session.CurrentDraft == null)
            {
                HandlePointerCancel(pointerId);
                return;
            }

            float scale = _getCanvasScale != null ? Mathf.Max(0.5f, _getCanvasScale()) : 1f;
            float threshold = Mathf.Max(DragThresholdPixels, 10f * scale);

            if (!_isDragging && (screenPos - _downScreenPos).magnitude >= threshold)
            {
                _isDragging = true;
                _inspectedUnitId = null;
                _holdCandidateUnitId = -1;
                _selectedCell = _downCell;
                HighlightDestinations(session, _downCell);
            }

            if (_isDragging)
            {
                DraftSquad src = session.CurrentDraft.GetSquadAt(_downCell);
                if (src == null)
                {
                    HandlePointerCancel(pointerId);
                    return;
                }
                UnitDef unit = session.Catalog.GetUnit(src.UnitId);
                // Lifted ghost follows above the finger so touch never covers it.
                Vector2 ghostScreen = screenPos + new Vector2(0f, FingerGhostOffsetDp * scale);
                Vector3 ghostWorld = _board.ScreenPointToBoardPlane(ghostScreen, 0.95f);
                _board.ShowDragGhost(unit, src.Tier, ghostWorld);
            }
        }

        public void HandlePointerUp(int pointerId, Vector2 screenPos)
        {
            if (_activePointerId == NoPointer || pointerId != _activePointerId)
            {
                return;
            }

            bool wasDragging = _isDragging;
            bool startedOnSquad = _hasSquadOnDown;
            CellRef downCell = _downCell;
            bool wasHoldingInspect = _inspectedUnitId.HasValue;

            _activePointerId = NoPointer;
            _isDragging = false;
            _hasSquadOnDown = false;
            _holdCandidateUnitId = -1;
            _holdElapsed = 0f;
            _inspectedUnitId = null;
            _board.HideDragGhost();

            if (wasHoldingInspect && !wasDragging)
            {
                return;
            }

            if (_isBlockedByModal != null && _isBlockedByModal())
            {
                return;
            }

            GameSession session = _getSession();
            if (session == null || session.State != GameState.Draft || session.CurrentDraft == null)
            {
                return;
            }

            CellRef upCell;
            bool hitCell = _board.ScreenPointToCell(screenPos, out upCell);

            if (wasDragging)
            {
                _selectedCell = null;
                _board.ResetPlayerHighlights(session.CurrentNode);
                if (!hitCell || upCell == downCell)
                {
                    return;
                }
                DraftResult dragResult = session.MoveOrMerge(downCell, upCell);
                _onDraftMoveCompleted?.Invoke(dragResult, downCell, upCell);
                return;
            }

            // Tap-squad-then-tap-cell path.
            if (!hitCell)
            {
                _selectedCell = null;
                _board.ResetPlayerHighlights(session.CurrentNode);
                return;
            }

            if (!_selectedCell.HasValue)
            {
                if (startedOnSquad)
                {
                    _selectedCell = downCell;
                    HighlightDestinations(session, downCell);
                }
                else
                {
                    _board.ResetPlayerHighlights(session.CurrentNode);
                }
                return;
            }

            CellRef selected = _selectedCell.Value;
            if (upCell == selected)
            {
                _selectedCell = null;
                _board.ResetPlayerHighlights(session.CurrentNode);
                return;
            }

            DraftResult tapResult = session.MoveOrMerge(selected, upCell);
            if (tapResult.Success)
            {
                _selectedCell = null;
                _board.ResetPlayerHighlights(session.CurrentNode);
                _onDraftMoveCompleted?.Invoke(tapResult, selected, upCell);
            }
            else
            {
                // Keep feedback clear and allow immediate re-selection if player tapped a different squad.
                _onDraftMoveCompleted?.Invoke(tapResult, selected, upCell);
                DraftSquad tappedSquad = session.CurrentDraft.GetSquadAt(upCell);
                if (tappedSquad != null)
                {
                    _selectedCell = upCell;
                    HighlightDestinations(session, upCell);
                }
                else
                {
                    _selectedCell = null;
                    _board.ResetPlayerHighlights(session.CurrentNode);
                }
            }
        }

        public void HandlePointerCancel(int pointerId)
        {
            if (_activePointerId == NoPointer || pointerId != _activePointerId)
            {
                return;
            }
            CancelActivePointer();
            GameSession session = _getSession();
            if (session != null && session.CurrentNode != null)
            {
                if (_selectedCell.HasValue)
                {
                    HighlightDestinations(session, _selectedCell.Value);
                }
                else
                {
                    _board.ResetPlayerHighlights(session.CurrentNode);
                }
            }
        }

        public void HighlightDestinations(GameSession session, CellRef sourceCell)
        {
            if (session == null || session.CurrentDraft == null || session.CurrentNode == null)
            {
                return;
            }

            NodeDef node = session.CurrentNode;
            DraftSession draft = session.CurrentDraft;
            DraftSquad src = draft.GetSquadAt(sourceCell);
            _board.ResetPlayerHighlights(node);

            if (src == null)
            {
                return;
            }

            _board.SetPlayerCellHighlight(sourceCell, CellHighlight.Selected);

            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                if (c == sourceCell) continue;
                if (!BoardGeometry.IsSlotOpen(node.Level, node.Slots, s))
                {
                    _board.SetPlayerCellHighlight(c, CellHighlight.Closed);
                    continue;
                }
                _board.SetPlayerCellHighlight(c, ClassifyTarget(draft, node, src, c));
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                if (c == sourceCell) continue;
                _board.SetPlayerCellHighlight(c, ClassifyTarget(draft, node, src, c));
            }
        }

        private static CellHighlight ClassifyTarget(DraftSession draft, NodeDef node, DraftSquad src, CellRef dstCell)
        {
            DraftSquad dst = draft.GetSquadAt(dstCell);
            if (dst == null)
            {
                return CellHighlight.Legal;
            }
            if (string.Equals(src.UnitId, dst.UnitId, StringComparison.Ordinal)
                && src.Tier == dst.Tier
                && src.Tier < node.MaxTier)
            {
                return CellHighlight.Match;
            }
            return CellHighlight.Legal;
        }

        private void CancelActivePointer()
        {
            _activePointerId = NoPointer;
            _isDragging = false;
            _hasSquadOnDown = false;
            _holdCandidateUnitId = -1;
            _holdElapsed = 0f;
            _inspectedUnitId = null;
            _board.HideDragGhost();
        }
    }
}
