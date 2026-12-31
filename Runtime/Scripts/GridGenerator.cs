using UnityEngine;
using System.Collections.Generic;
using VRC;
using Andrey04o.Chess.RaycastButton;

#if UNITY_EDITOR
using UnityEditor;
#endif
namespace Andrey04o.Chess {
    public class GridGenerator : MonoBehaviour
    {
        public Pieces pieces;
        public Piece piecePrefab;
        public Pieces piecesPrefab;
        [SerializeField] private Cell cellPrefab;
        [SerializeField] private Line linePrefab;
        [SerializeField] private GameField fieldPrefab;
        [SerializeField] private int gridWidth = 10;
        [SerializeField] private int gridHeight = 20;
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private float padding = 0.1f;
        List<Piece> piecesList = new List<Piece>();
        List<Piece> kingsList = new List<Piece>();
        public StationDesktopView stationDesktopView;
        public Material materialBlack;
        public Material materialWhite;
        public TileTouch tileTouchPrefab;
        public BoxCollider interfaceCollider;
        public Transform buttonContainer;
        public TouchControls touchControls;
        List<TileTouch> tileTouches = new List<TileTouch>();
        public TileRaycastHandler tileRaycastHandlerTouch;
        public TileRaycastHandler tileRaycastHandlerDesktop;
        public RectTransform cursorTouch;
        public Camera cameraDesktop;
        public Canvas canvasDesktop;
        public ChessButtons chessButtons;
        public OwnerManager ownerManager;
        public Locker lockerWhite;
        public Locker lockerBlack;
        public Player playerPrefab;
        public List<Piece> piecesListPlayer = new List<Piece>(16);
        public List<Player> playersList = new List<Player>();
        private Transform gridContainer;
        #if UNITY_EDITOR
        public void GenerateGrid()
        {
            // Clear existing grid if any
            if (gridContainer != null)
            {
                DestroyImmediate(gridContainer.gameObject);
            }

            // Create container for grid cells
            GameField gameField = PrefabUtility.InstantiatePrefab(fieldPrefab, this.transform) as GameField;
            
            gameField.transform.SetParent(transform);
            gameField.transform.localPosition = Vector3.zero;

            Pieces pieces = PrefabUtility.InstantiatePrefab(piecesPrefab, this.transform) as Pieces;
            pieces.transform.SetParent(gameField.transform);
            //pieces.gameObject.SetActive(false);
            gameField.pieces = pieces;
            stationDesktopView.gameField = gameField;
            Vector3 cellPosition = new Vector3(0, 0, 0);
            List<Cell> cells = new List<Cell>();
            List<Cell> cells2 = new List<Cell>();
            List<Line> lines = new List<Line>();
            // Generate grid cells
            for (int y = 0; y < gridHeight; y++)
            {
                Line line = PrefabUtility.InstantiatePrefab(linePrefab, gameField.transform) as Line;
                float yPos = -y * (cellSize + padding);
                cellPosition = new Vector3(0, 0, yPos);
                line.transform.localPosition = cellPosition;
                line.name = $"Line_{y}";
                for (int x = 0; x < gridWidth; x++)
                {
                    // Calculate position with padding
                    float xPos = x * (cellSize + padding);

                    cellPosition = new Vector3(xPos, 0, 0);

                    // Instantiate prefab using PrefabUtility
                    Cell cell = PrefabUtility.InstantiatePrefab(cellPrefab, line.transform) as Cell;
                    
                    if (cell != null)
                    {
                        if ((cells2.Count + lines.Count) % 2 == 1) {
                            cell.meshRenderer.sharedMaterial = materialBlack;
                            cell.materialNormal = materialBlack;
                            cell.materialNormalNormal = materialBlack;
                            cell.materialCurrent = materialBlack;
                            cell.materialAttackColored = materialBlack;
                        } else {
                            cell.meshRenderer.sharedMaterial = materialWhite;
                            cell.materialNormal = materialWhite;
                            cell.materialNormalNormal = materialWhite;
                            cell.materialCurrent = materialWhite;
                            cell.materialAttackColored = materialWhite;
                        }
                        cell.transform.localPosition = cellPosition;
                        cell.name = $"Cell_{x}_{y}";
                        cell.line = line;
                        cell.index = (byte)cells.Count;
                        cells.Add(cell);
                        cell.position = (byte)cells2.Count;
                        cells2.Add(cell); 
                        cell.gameField = gameField;
                    }
                }
                line.cells = cells.ToArray();
                line.gameField = gameField;
                EditorUtility.SetDirty(line);
                line.index = (byte)lines.Count;
                lines.Add(line);
                cells.Clear();
            }
            gameField.lines = lines.ToArray();
            gameField.cells = cells2.ToArray();
            
            gameField.tileRaycastHandler = tileRaycastHandlerDesktop;
            gameField.tileRaycastHandler2 = tileRaycastHandlerTouch;
            
            lines.Clear();
            
            piecesList.Clear();
            kingsList.Clear();
            playersList.Clear();
            foreach (TileTouch tileTouch in tileTouches) {
                if (tileTouch == null) continue;
                DestroyImmediate(tileTouch.gameObject);
            }
            tileTouches.Clear();
            // Create buttons above cells via raycast
            CreateButtonsAboveCells(gameField);

            // Place chess pieces
            PlaceChessPieces(gameField);
            
            pieces.InTableAll = piecesList.ToArray();
            pieces.allKings = kingsList.ToArray();
            pieces.players = playersList.ToArray();
            Debug.Log(pieces.InTableAll.Length);
            Debug.Log(piecesList.Count);
            gameField.promotionPiece = byte.MaxValue;
            gameField.pieceAttackKing = byte.MaxValue;
            gameField.idPreviousPositionMoved = byte.MaxValue;
            gameField.idPositionMoved = byte.MaxValue;
            EditorUtility.SetDirty(pieces);
            gameField.CalcAttacks();
            foreach(Cell cell in cells2) {
                EditorUtility.SetDirty(cell);
                
            }
            cells2.Clear();
            touchControls.tileTouches = tileTouches.ToArray();
            touchControls.gameField = gameField;
            gameField.touchControls = touchControls;
            EditorUtility.SetDirty(touchControls);
            cameraDesktop.orthographicSize = transform.lossyScale.x;
            float scale = 1 / transform.lossyScale.x;
            cameraDesktop.transform.localScale = new Vector3(scale, scale, scale);
            gameField.PackSyncData();
            gameField.syncDataOriginal = gameField.syncData;
            gameField.ownerManager = ownerManager;
            ownerManager.gameField = gameField;
            lockerWhite.gameField = gameField;
            lockerBlack.gameField = gameField;
            EditorUtility.SetDirty(gameField);
            EditorUtility.SetDirty(ownerManager);
            EditorUtility.SetDirty(cameraDesktop);
            EditorUtility.SetDirty(stationDesktopView);
            EditorUtility.SetDirty(lockerWhite);
            EditorUtility.SetDirty(lockerBlack);
            
            chessButtons.gameField = gameField;
            EditorUtility.SetDirty(chessButtons);
        }
        
        public void CreateTouchTiles(GameField gameField) {
            for (int i = buttonContainer.childCount - 1; i >= 0; i--) {
                Transform child = buttonContainer.GetChild(i);
                if (child.GetComponent<TileTouch>() == null) continue;
                Undo.DestroyObjectImmediate(child.gameObject);
            }
            tileTouches.Clear();
            FitTouchCanvas(gameField);
            CreateButtonsAboveCells(gameField);
            touchControls.tileTouches = tileTouches.ToArray();
            touchControls.gameField = gameField;
            gameField.touchControls = touchControls;
            gameField.tileRaycastHandler2 = tileRaycastHandlerTouch;
            EditorUtility.SetDirty(touchControls);
            EditorUtility.SetDirty(gameField);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
        void FitTouchCanvas(GameField gameField) {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            float sizeCell = 0f;
            foreach (Cell cell in gameField.cells) {
                if (cell == null) continue;
                Vector3 pos = cell.transform.position;
                if (pos.x < minX) minX = pos.x;
                if (pos.x > maxX) maxX = pos.x;
                if (pos.z < minZ) minZ = pos.z;
                if (pos.z > maxZ) maxZ = pos.z;
                if (sizeCell == 0f) sizeCell = cell.meshRenderer.bounds.size.x;
            }
            RectTransform rectCanvas = interfaceCollider.GetComponent<RectTransform>();
            Undo.RecordObject(rectCanvas, "Fit touch canvas");
            Undo.RecordObject(interfaceCollider, "Fit touch canvas");
            Vector3 center = new Vector3((minX + maxX) * 0.5f, rectCanvas.position.y, (minZ + maxZ) * 0.5f);
            rectCanvas.position = center;
            float scale = rectCanvas.lossyScale.x;
            Vector2 size = new Vector2((maxX - minX + sizeCell * 1.05f) / scale, (maxZ - minZ + sizeCell * 1.05f) / scale);
            rectCanvas.sizeDelta = size;
            interfaceCollider.size = new Vector3(size.x, size.y, interfaceCollider.size.z);
            EditorUtility.SetDirty(rectCanvas);
            EditorUtility.SetDirty(interfaceCollider);
        }
        private void CreateButtonsAboveCells(GameField gameField)
        {
            int buttonCount = 0;
            foreach (Cell cell in gameField.cells) {
                if (cell == null) continue;
                TileTouch tileTouch = PrefabUtility.InstantiatePrefab(tileTouchPrefab, buttonContainer) as TileTouch;
                if (tileTouch == null) continue;
                Undo.RegisterCreatedObjectUndo(tileTouch.gameObject, "Create touch tiles");
                Vector3 pos = buttonContainer.InverseTransformPoint(cell.transform.position);
                pos.z = 0;
                tileTouch.transform.localPosition = pos;
                tileTouch.transform.localRotation = Quaternion.identity;
                tileTouch.name = "Tile_" + cell.name;
                tileTouch.raycastHandler = tileRaycastHandlerTouch;
                tileTouch.cell = cell.GetComponentInChildren<RaycastButton.Cell>(true);
                tileTouch.cursor = cursorTouch;
                tileTouch.scrollRect.content = tileTouch.cursor;
                tileTouches.Add(tileTouch);
                EditorUtility.SetDirty(tileTouch);
                buttonCount++;
            }
            Debug.Log("Created " + buttonCount + " touch tiles");
        }
        
        byte idChess = 0;
        private void PlaceChessPieces(GameField gameField)
        {
            if (pieces == null)
            {
                Debug.LogWarning("Pieces reference is not set!");
                return;
            }
            idChess = 0;
            // Place white pieces (bottom rows, y = 6 and 7 for 8x8 grid)
            PlacePiecesForPlayer(gameField, 6, 7, pieces.materialsSide[0], 0);
            
            // Place black pieces (top rows, y = 0 and 1 for 8x8 grid)
            PlacePiecesForPlayer(gameField, 1, 0, pieces.materialsSide[1], 1);
        }
        
        private void PlacePiecesForPlayer(GameField gameField, int pawnRow, int backRow, Material material, byte side)
        {
            if (gameField.lines.Length < backRow + 1) return;
            Player player = PrefabUtility.InstantiatePrefab(this.playerPrefab, this.transform) as Player;
            //player.transform.parent = pieces.transform;
            
            player.side = side;
            piecesListPlayer.Clear();
            
            Line pawnLine = gameField.lines[pawnRow];
            Line backLine = gameField.lines[backRow];
            
            // Place pawns
            for (int x = 0; x < 8 && x < pawnLine.cells.Length; x++)
            {
                PlacePiece(gameField, pieces.pawn, pawnLine.cells[x], material, player);
            }
            
            // Place back row pieces
            if (backLine.cells.Length >= 8)
            {
                PlacePiece(gameField, pieces.rook, backLine.cells[0], material, player);
                PlacePiece(gameField, pieces.knight, backLine.cells[1], material, player);
                PlacePiece(gameField, pieces.bishop, backLine.cells[2], material, player);
                PlacePiece(gameField, pieces.queen, backLine.cells[3], material, player);
                PlacePiece(gameField, pieces.king, backLine.cells[4], material, player);
                PlacePiece(gameField, pieces.bishop, backLine.cells[5], material, player);
                PlacePiece(gameField, pieces.knight, backLine.cells[6], material, player);
                PlacePiece(gameField, pieces.rook, backLine.cells[7], material, player);
            }
            player.pieces = piecesListPlayer.ToArray();
            player.transform.SetParent(gameField.transform);

                if (side == 1) {
                    player.forward = new Vector2Int(0,1);
                    player.left = new Vector2Int(1,0);
                    player.promotionAngle = new Vector3(0, 180, 0); 
                } else {
                    player.forward = new Vector2Int(0,-1);
                    player.left = new Vector2Int(-1,0);
                    player.promotionAngle = new Vector3(0, 0, 0); 
                }
            playersList.Add(player);
        }
        
        private void PlacePiece(GameField gameField, MoveSet piecePrefab, Cell cell, Material material, Player player)
        {
            if (piecePrefab == null || cell == null) return;
            //PrefabUtility.GetPrefabObject(piecePrefab)
            Piece piece = PrefabUtility.InstantiatePrefab(this.piecePrefab, player.transform) as Piece;
            piece.gameField = gameField;
            //if (piece == null) piece = PrefabUtility.InstantiatePrefab(PrefabUtility.GetOriginalSourceRootWhereGameObjectIsAdded(piecePrefab.gameObject), cell.transform) as Piece;
            if (piece != null)
            {
                if (player.side == 1) {
                    piece.forward = new Vector2Int(0,1);
                    piece.left = new Vector2Int(1,0);
                    piece.promotion.rotation.eulerAngles = new Vector3(0, 180, 0); 
                } else {
                    piece.forward = new Vector2Int(0,-1);
                    piece.left = new Vector2Int(-1,0);
                    piece.promotion.rotation.eulerAngles = new Vector3(0, 0, 0); 
                }
                piece.promotion.transform.localRotation = piece.promotion.rotation;
                piece.rotationConstraint.Sources.Add(new VRC.Dynamics.VRCConstraintSource(stationDesktopView.desktopControl.transform, 1f));
                piece.promotion.rotationConstraint.Sources.Add(new VRC.Dynamics.VRCConstraintSource(stationDesktopView.desktopControl.transform, 1f));
                piece.transform.position = cell.positionPiece.transform.position;
                cell.pieceCurrent = piece;
                // Apply material to the visible model
                piece.meshRenderer.material = material;
                piece.ChangeType(piecePrefab.indexType);
                piece.position = cell.position;
                piece.id = idChess;
                idChess++;
                piecesList.Add(piece);
                piece.positionPrevious = piece.position;
                cell.PlacePiece(piece);
                piece.isNotMoved = 0;
                piece.originalPosition = piece.position;
                piece.originalIndexType = piece.indexType;
                if (pieces.king == piecePrefab) {
                    kingsList.Add(piece);
                    player.king = piece;
                }
                piecesListPlayer.Add(piece);
                EditorUtility.SetDirty(cell);
                EditorUtility.SetDirty(piece);
                EditorUtility.SetDirty(piece.promotion);
            }
        }
        #endif

        public void ClearGrid()
        {
            if (gridContainer != null)
            {
                DestroyImmediate(gridContainer.gameObject);
                gridContainer = null;
            }
        }
    }
}