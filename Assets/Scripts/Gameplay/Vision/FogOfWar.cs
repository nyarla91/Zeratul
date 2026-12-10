using System;
using System.Collections.Generic;
using System.Linq;
using _Core;
using Cysharp.Threading.Tasks;
using Gameplay.Data.Configs;
using Gameplay.Player;
using Save.Data;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using Zenject;

namespace Gameplay.Vision
{
    public class FogOfWar : MonoBehaviour
    {
        [SerializeField] private VisionConfig _config;
        [SerializeField] private SpriteMask _spriteMask;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color32 _hiddenColor;
        [SerializeField] private float _hiddenFadeSpeed;
        [SerializeField] private Color32 _scoutedColor;
        [SerializeField] private float _scoutedFadeSpeed;
        [SerializeField] private Color32 _revealedColor;
        [SerializeField] private float _revealedFadeSpeed;
        [SerializeField] private Color32 _enemyRevealedColor;
        [SerializeField] private float _enemyRevealedFadeSpeed;
        [SerializeField] private Color32 _enemyHighlightedColor;
        [SerializeField] private float _enemyHighlightedFadeSpeed;

        private bool _isBusy;
            
        private Sprite TargetSprite => _spriteRenderer.sprite;

        private bool _loaded;
        private FogOfWarCell[] _cells;
        private Color32[] _playerBuffer;

        public FogOfWarCell[] Cells => _cells;
        public bool DisplayEnemyVision { get; set; }

        [Inject] private VisionMap VisionMap { get; set; }
        [Inject] private PlayerSelection Selection { get; set; }
        [Inject] private CutscenePause CutscenePause { get; set; }

        private void Awake()
        {
            _isBusy = true;
            int width = _config.FogDimensions.x;
            int height = _config.FogDimensions.y;
            
            _cells = new FogOfWarCell[width * height];
            _playerBuffer = new Color32[width * height];
            
            CreateTextureForRenderer(_spriteRenderer, width, height);
            
            this.FixedUpdateAsObservable()
                .Where(_ => ! _isBusy)
                .Subscribe(_ => Repaint());
        }

        private void CreateTextureForRenderer(SpriteRenderer spriteRenderer, int width, int height)
        {
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            
            Color32[] clear = new Color32[width * height];
            for (int i = 0; i < clear.Length; i++)
                clear[i] = _hiddenColor;

            texture.SetPixelData(clear, 0);
            texture.Apply(false);
            
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0, 0),
                1f
            );

            spriteRenderer.sprite = sprite;
            _spriteMask.sprite = sprite;
        }

        private async void Start()
        {
            transform.localScale = _config.FogPixelScale * Vector3.one;
            
            if ( ! _loaded)
                Fill(FogOfWarCell.Hidden);
            await Paint();
            _isBusy = false;
        }

        public async void ReproduceFromSaveData(MapSaveSystem payload)
        {
            _cells = payload.cells;
            _loaded = true;
            DisplayEnemyVision = payload.displayEnemyVision;
            await Paint();
        }

        public async UniTask Repaint()
        {
            _isBusy = true;

            HashSet<Bounds> playerBounds = new();
            foreach (Bounds bounds in VisionMap.PlayerBounds)
            {
                playerBounds.Add(bounds);
            }
            HashSet<VisionResult> playerVision = new();
            foreach (VisionSource source in VisionMap.PlayerVisionSources)
            {
                playerVision.Add(source.Result);
            }
            HashSet<VisionResult> enemyVision = new();
            foreach (VisionSource source in VisionMap.EnemyVisionSources)
            {
                if (source.Result.IsMuted())
                    continue;
                enemyVision.Add(source.Result);
            }
            VisionResult highlightedEnemyVision = Selection.IsUncontrollableSelected
            
                ? Selection.SelectedUnits[0].Sight?.VisionSource.Result ?? default
                : default;
                
            await UniTask.RunOnThreadPool(() =>
            {
                for (int i = 0; i < _cells.Length; i++)
                {
                    int x = i % _config.FogDimensions.x;
                    int y = i / _config.FogDimensions.x;
                    
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f) * _config.FogPixelScale;
                    FogOfWarCell rawCell = GetCellForPoint();
                    _cells[i] = rawCell == FogOfWarCell.Hidden
                        ? _cells[i] == FogOfWarCell.Hidden ? FogOfWarCell.Hidden : FogOfWarCell.Scouted
                        : rawCell;
            
                    FogOfWarCell GetCellForPoint()
                    {
                        if (IsPointInBounds(point, playerBounds) && IsPointVisible(point, playerVision))
                        {
                            return (DisplayEnemyVision && CutscenePause.IsUnpaused) switch
                            {
                                true when highlightedEnemyVision.IsPointVisible(point) => FogOfWarCell.EnemyHighlighted,
                                true when IsPointVisible(point, enemyVision) => FogOfWarCell.EnemyRevealed,
                                _ => FogOfWarCell.Revealed
                            };
                        }
                        return FogOfWarCell.Hidden;
                    }
                }
            });
            await Paint();
            _isBusy = false;
        }

        private async UniTask Paint()
        {
            await UniTask.RunOnThreadPool(() =>
            {
                for (int i = 0; i < _cells.Length; i++)
                {
                    FogOfWarCell cell = Cells[i];

                    float fadeSpeed = cell switch
                    {
                        FogOfWarCell.Hidden => _hiddenFadeSpeed,
                        FogOfWarCell.Scouted => _scoutedFadeSpeed,
                        FogOfWarCell.Revealed => _revealedFadeSpeed,
                        FogOfWarCell.EnemyRevealed => _enemyRevealedFadeSpeed,
                        FogOfWarCell.EnemyHighlighted => _enemyHighlightedFadeSpeed,
                        _ => throw new ArgumentOutOfRangeException()
                    };

                    Color32 targetPlayerColor = cell switch
                    {
                        FogOfWarCell.Hidden => _hiddenColor,
                        FogOfWarCell.Scouted => _scoutedColor,
                        FogOfWarCell.Revealed => _revealedColor,
                        FogOfWarCell.EnemyRevealed => _enemyRevealedColor,
                        FogOfWarCell.EnemyHighlighted => _enemyHighlightedColor,
                        _ => throw new ArgumentOutOfRangeException()
                    };
                    _playerBuffer[i] = Color32.Lerp(_playerBuffer[i], targetPlayerColor, fadeSpeed);
                }
            });
            
            TargetSprite.texture.SetPixelData(_playerBuffer, 0);
            TargetSprite.texture.Apply(false);
        }

        private bool IsPointInBounds(Vector2 point, HashSet<Bounds> sourceBounds)
        {
            foreach (Bounds bounds in sourceBounds)
            {
                if (point.x >= bounds.min.x && point.x <= bounds.max.x 
                    && point.y >= bounds.min.y && point.y <= bounds.max.y)
                    return true;
            }
            return false;
        }

        private bool IsPointVisible(Vector2 point, HashSet<VisionResult> vision)
        {
            foreach (VisionResult visionSource in vision)
            {
                if (visionSource.IsPointVisible(point))
                    return true;
            }
            return false;
        }

        private void Fill(FogOfWarCell cell)
        {
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = cell;
            }
        }
    }
}