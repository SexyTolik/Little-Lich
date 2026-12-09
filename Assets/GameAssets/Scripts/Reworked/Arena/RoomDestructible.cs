using UnityEngine;
using UnityEngine.Tilemaps;
using System;
using System.Collections.Generic;
namespace LittleLich.Reworked
{
    public sealed class RoomDestructible : MonoBehaviour
    {
        public bool Objective, MeleeOnly=true;
        public BoxCollider2D Blocker;
        public BoxCollider2D[] AdditionalBlockers=Array.Empty<BoxCollider2D>();
        public GameObject Artwork;
        public GameObject Rubble;
        public SpriteRenderer HealthTrack,HealthFill;
        [Serializable]
        public sealed class TileArtworkGroup
        {
            public Tilemap Map;
            public Vector3Int[] Cells=Array.Empty<Vector3Int>();
        }
        public TileArtworkGroup[] TileArtwork=Array.Empty<TileArtworkGroup>();
        struct TileState
        {
            public Tilemap Map;public Vector3Int Cell;public TileBase Tile;
            public Color Color;public Matrix4x4 Matrix;public TileFlags Flags;
        }
        readonly List<TileState> originalTiles=new();
        bool tilesCaptured;
        public float Health { get; private set; }
        public bool Broken=>Health<=0;
        RoomEnvironment room;
        float maximum;
        Vector3 fillScale,fillPosition;
        bool barReady;
        public void ResetForRoom(RoomEnvironment owner)
        {
            room=owner;maximum=Objective?owner.Balance.SourceHealth:owner.Balance.PropHealth;Health=maximum;
            if(!tilesCaptured)
            {
                foreach(var group in TileArtwork)if(group.Map)foreach(var cell in group.Cells)
                    originalTiles.Add(new TileState{Map=group.Map,Cell=cell,Tile=group.Map.GetTile(cell),Color=group.Map.GetColor(cell),Matrix=group.Map.GetTransformMatrix(cell),Flags=group.Map.GetTileFlags(cell)});
                tilesCaptured=true;
            }
            foreach(var tile in originalTiles)if(tile.Map)
            {
                tile.Map.SetTile(tile.Cell,tile.Tile);tile.Map.SetTileFlags(tile.Cell,TileFlags.None);
                tile.Map.SetColor(tile.Cell,tile.Color);tile.Map.SetTransformMatrix(tile.Cell,tile.Matrix);tile.Map.SetTileFlags(tile.Cell,tile.Flags);
            }
            if(HealthFill&&!barReady){fillScale=HealthFill.transform.localScale;fillPosition=HealthFill.transform.localPosition;barReady=true;}
            if(Blocker)Blocker.enabled=true;foreach(var blocker in AdditionalBlockers)if(blocker)blocker.enabled=true;
            if(Artwork)Artwork.SetActive(true);if(Rubble)Rubble.SetActive(false);RefreshBar();
        }
        public bool Damage(UnitActor source,float amount,bool melee)
        {
            if(!room||Broken||!source||!source.Vitals.Alive||!source.Session.CanAct||(!melee&&MeleeOnly)||amount<=0)return false;
            // Enemy swings can break cover, but cannot destroy the room's objective for the player.
            if(Objective&&source.Team==Allegiance.Enemy)return false;
            float multiplier=source.EnvironmentDamage*(source.Team==Allegiance.Player?source.Session.Run.WeaponDamage:source.Team==Allegiance.Minion?source.Session.Run.MinionDamage:1);
            Health=Mathf.Max(0,Health-amount*multiplier);RefreshBar();
            source.Session.Effects.Debris(transform.position,new Color(.6f,.52f,.65f));
            if(!Broken)return true;
            if(Blocker)Blocker.enabled=false;foreach(var blocker in AdditionalBlockers)if(blocker)blocker.enabled=false;
            if(Artwork)Artwork.SetActive(false);
            foreach(var tile in originalTiles)if(tile.Map)tile.Map.SetTile(tile.Cell,null);
            if(Rubble)Rubble.SetActive(true);
            Physics2D.SyncTransforms();source.Session.Navigation.Initialize();
            if(Objective)room.SourceDestroyed();
            return true;
        }
        void RefreshBar()
        {
            if(HealthTrack)HealthTrack.enabled=!Broken&&(Objective||Health<maximum);
            if(HealthFill)
            {
                HealthFill.enabled=!Broken&&(Objective||Health<maximum);float ratio=Mathf.Clamp01(Health/maximum);
                var s=fillScale;s.x*=ratio;HealthFill.transform.localScale=s;
                HealthFill.transform.localPosition=fillPosition-Vector3.right*((1-ratio)*HealthFill.sprite.bounds.size.x*fillScale.x*.5f);
            }
        }
        public Vector2 ClosestPoint(Vector2 point)
        {
            Vector2 nearest=Blocker?Blocker.bounds.ClosestPoint(point):(Vector2)transform.position;
            foreach(var blocker in AdditionalBlockers)if(blocker&&Vector2.SqrMagnitude(blocker.ClosestPoint(point)-point)<Vector2.SqrMagnitude(nearest-point))nearest=blocker.ClosestPoint(point);
            return nearest;
        }
    }
}
