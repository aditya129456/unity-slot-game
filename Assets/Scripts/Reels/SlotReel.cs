using System;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Reels
{
    /// <summary>
    /// Controls a single vertical slot reel with smooth wrapping, velocity ramp-up,
    /// subtle anticipation kick, and an EaseOutBack spring landing onto the target symbol.
    /// </summary>
    public class SlotReel : MonoBehaviour
    {
        public enum ReelState
        {
            Idle,
            Anticipating,
            Spinning,
            Locking
        }

        [Header("Layout")]
        [SerializeField] private float cellHeight = 104f;
        [SerializeField] private float maxSpinSpeed = 2350f;
        [SerializeField] private float accelerationTime = 0.18f;
        [SerializeField] private float lockDuration = 0.42f;
        [SerializeField] private List<ReelSymbolView> symbolTiles = new List<ReelSymbolView>();

        private PaytableConfigAsset _paytable;
        private readonly SymbolType[] _stripOrder =
        {
            SymbolType.Cherry,
            SymbolType.Bell,
            SymbolType.TripleBar,
            SymbolType.Seven,
            SymbolType.WildStar
        };

        private ReelState _state = ReelState.Idle;
        private float _scrollOffset;
        private float _spinElapsed;
        private float _stopAtTime;
        private float _currentSpeed;
        private float _lockElapsed;
        private float _lockStartOffset;
        private long _targetSlotIndex;
        private long[] _tileSlotIndices;
        private SymbolType _targetSymbol;
        private int _stripCursor;
        private int _reelIndex;
        private Action<int> _onStoppedCallback;

        public ReelState State => _state;
        public SymbolType CenterSymbol => _targetSymbol;

        public void Initialize(int reelIndex, PaytableConfigAsset paytable, List<ReelSymbolView> tiles = null)
        {
            _reelIndex = reelIndex;
            _paytable = paytable;
            if (tiles != null && tiles.Count > 0)
            {
                symbolTiles = tiles;
            }

            _tileSlotIndices = new long[symbolTiles.Count];
            _stripCursor = reelIndex * 2;
            _scrollOffset = 0f;
            _targetSymbol = _stripOrder[reelIndex % _stripOrder.Length];

            for (int i = 0; i < symbolTiles.Count; i++)
            {
                _tileSlotIndices[i] = long.MinValue;
            }

            // Initialize starting symbols cleanly so center tile shows initial symbol.
            UpdateTilePositions(forceAssignTargetAtSlot: 0, target: _targetSymbol);
        }

        public void StartSpin(SymbolType targetSymbol, float spinDuration, Action<int> onStopped)
        {
            _targetSymbol = targetSymbol;
            _stopAtTime = Mathf.Max(0.35f, spinDuration);
            _onStoppedCallback = onStopped;
            _spinElapsed = 0f;
            _currentSpeed = 0f;
            _targetSlotIndex = -1;
            _state = ReelState.Anticipating;

            for (int i = 0; i < symbolTiles.Count; i++)
            {
                symbolTiles[i].ResetVisualState();
            }
        }

        public void ExtendSpin(float extraSeconds)
        {
            if (_state == ReelState.Spinning || _state == ReelState.Anticipating)
            {
                _stopAtTime += extraSeconds;
            }
        }

        public void HighlightCenterSymbol(Color accentColor)
        {
            ReelSymbolView center = GetCenterTile();
            if (center != null)
            {
                center.PlayWinPulse(accentColor);
            }
        }

        private ReelSymbolView GetCenterTile()
        {
            ReelSymbolView best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < symbolTiles.Count; i++)
            {
                float d = Mathf.Abs(symbolTiles[i].RectTransform.anchoredPosition.y);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = symbolTiles[i];
                }
            }
            return best;
        }

        private void Update()
        {
            if (_state == ReelState.Idle || symbolTiles.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            _spinElapsed += dt;

            switch (_state)
            {
                case ReelState.Anticipating:
                    UpdateAnticipation(dt);
                    break;
                case ReelState.Spinning:
                    UpdateSpinning(dt);
                    break;
                case ReelState.Locking:
                    UpdateLocking(dt);
                    break;
            }
        }

        private void UpdateAnticipation(float dt)
        {
            const float antDuration = 0.08f;
            float t = Mathf.Clamp01(_spinElapsed / antDuration);
            // Brief upward kick before dropping downward into spin.
            float kick = -Mathf.Sin(t * Mathf.PI) * 14f;
            float baseOffset = _targetSlotIndex >= 0 ? _targetSlotIndex * cellHeight : Mathf.Round(_scrollOffset / cellHeight) * cellHeight;
            UpdateTilePositionsAtOffset(baseOffset + kick, 0f);

            if (_spinElapsed >= antDuration)
            {
                _scrollOffset = baseOffset;
                _state = ReelState.Spinning;
            }
        }

        private void UpdateSpinning(float dt)
        {
            float accelProgress = Mathf.Clamp01((_spinElapsed - 0.08f) / Mathf.Max(0.05f, accelerationTime));
            // Smooth cubic ramp-up to full reel velocity.
            float easedAccel = 1f - Mathf.Pow(1f - accelProgress, 3f);
            _currentSpeed = maxSpinSpeed * easedAccel;
            _scrollOffset += _currentSpeed * dt;

            UpdateTilePositionsAtOffset(_scrollOffset, _currentSpeed / maxSpinSpeed);

            if (_spinElapsed >= _stopAtTime)
            {
                BeginLocking();
            }
        }

        private void BeginLocking()
        {
            _state = ReelState.Locking;
            _lockElapsed = 0f;
            _lockStartOffset = _scrollOffset;

            // Choose a slot 3 cells ahead so the target tile enters cleanly from above the mask.
            _targetSlotIndex = Mathf.CeilToInt(_scrollOffset / cellHeight) + 3;
            UpdateTilePositions(forceAssignTargetAtSlot: _targetSlotIndex, target: _targetSymbol);
        }

        private void UpdateLocking(float dt)
        {
            _lockElapsed += dt;
            float t = Mathf.Clamp01(_lockElapsed / Mathf.Max(0.1f, lockDuration));
            float eased = EaseOutBack(t, 1.35f);

            float targetOffset = _targetSlotIndex * cellHeight;
            _scrollOffset = Mathf.LerpUnclamped(_lockStartOffset, targetOffset, eased);

            float remainingRatio = Mathf.Clamp01(1f - t);
            UpdateTilePositions(forceAssignTargetAtSlot: _targetSlotIndex, target: _targetSymbol, stretchRatio: remainingRatio * 0.35f);

            if (t >= 1f)
            {
                _scrollOffset = targetOffset;
                UpdateTilePositions(forceAssignTargetAtSlot: _targetSlotIndex, target: _targetSymbol, stretchRatio: 0f);
                _state = ReelState.Idle;
                _onStoppedCallback?.Invoke(_reelIndex);
            }
        }

        private void UpdateTilePositionsAtOffset(float offset, float stretchRatio)
        {
            float saved = _scrollOffset;
            _scrollOffset = offset;
            UpdateTilePositions(-1, _targetSymbol, stretchRatio);
            _scrollOffset = saved;
        }

        private void UpdateTilePositions(long forceAssignTargetAtSlot, SymbolType target, float stretchRatio = 0f)
        {
            int count = symbolTiles.Count;
            float totalHeight = count * cellHeight;
            float halfBand = totalHeight * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float shifted = _scrollOffset - i * cellHeight;
                int wrapCount = Mathf.FloorToInt((shifted + halfBand) / totalHeight);
                long slotIdx = (long)wrapCount * count + i;
                float y = slotIdx * cellHeight - _scrollOffset;

                if (_tileSlotIndices[i] != slotIdx)
                {
                    _tileSlotIndices[i] = slotIdx;
                    SymbolType chosen = (forceAssignTargetAtSlot >= 0 && slotIdx == forceAssignTargetAtSlot)
                        ? target
                        : NextStripSymbol();
                    AssignTileSymbol(symbolTiles[i], chosen);
                }
                else if (forceAssignTargetAtSlot >= 0 && slotIdx == forceAssignTargetAtSlot && symbolTiles[i].CurrentSymbol != target)
                {
                    AssignTileSymbol(symbolTiles[i], target);
                }

                RectTransform rt = symbolTiles[i].RectTransform;
                rt.anchoredPosition = new Vector2(0f, y);
                symbolTiles[i].SetMotionStretch(stretchRatio);
            }
        }

        private void AssignTileSymbol(ReelSymbolView view, SymbolType symbol)
        {
            Sprite sprite = _paytable != null ? _paytable.GetSprite(symbol) : null;
            view.SetSymbol(symbol, sprite);
        }

        private SymbolType NextStripSymbol()
        {
            _stripCursor = (_stripCursor + 1) % _stripOrder.Length;
            return _stripOrder[_stripCursor];
        }

        /// <summary>
        /// Back-easing curve for tactile mechanical overshoot and spring settle on reel stop.
        /// </summary>
        private static float EaseOutBack(float t, float overshoot)
        {
            float inv = t - 1f;
            return 1f + inv * inv * ((overshoot + 1f) * inv + overshoot);
        }
    }
}
