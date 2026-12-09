using UnityEngine;
using UnityEngine.Rendering;

namespace LittleLich.Reworked
{
    [DisallowMultipleComponent]
    public sealed class UnitVisualSorting : MonoBehaviour
    {
        public bool Active {get;private set;}
        UnitActor actor;
        SortingGroup group;
        SpriteRenderer clear;
        int bodyLayer,weaponLayer,bodyOrder,weaponOrder;
        static Material clearMaterial;

        public void Initialize(UnitActor owner)
        {
            actor=owner;
            if(actor.Graphics){bodyLayer=actor.Graphics.sortingLayerID;bodyOrder=actor.Graphics.sortingOrder;}
            if(actor.HeldWeapon){weaponLayer=actor.HeldWeapon.sortingLayerID;weaponOrder=actor.HeldWeapon.sortingOrder;}
            group=gameObject.AddComponent<SortingGroup>();group.enabled=false;
        }
        public void SetActive(bool active)
        {
            if(Active==active)return;Active=active;group.enabled=active;
            if(active)
            {
                if(!clear&&actor.Graphics)
                {
                    if(!clearMaterial){clearMaterial=new Material(Resources.Load<Shader>("OccluderMask"));clearMaterial.SetFloat("_StencilValue",0);}
                    var go=new GameObject("Clear occlusion at visible body");go.transform.SetParent(actor.Graphics.transform,false);
                    clear=go.AddComponent<SpriteRenderer>();clear.sharedMaterial=clearMaterial;
                }
                Sync();
            }
            else
            {
                if(clear)clear.enabled=false;
                if(actor.Graphics){actor.Graphics.sortingLayerID=bodyLayer;actor.Graphics.sortingOrder=bodyOrder;}
                if(actor.HeldWeapon){actor.HeldWeapon.sortingLayerID=weaponLayer;actor.HeldWeapon.sortingOrder=weaponOrder;}
            }
        }
        public void Sync()
        {
            if(!Active)return;
            group.sortingLayerName=actor.Corpse?RoomVisualSorting.GroundDetails:RoomVisualSorting.World;group.sortingOrder=0;
            if(actor.Graphics){actor.Graphics.sortingLayerName=RoomVisualSorting.World;actor.Graphics.sortingOrder=0;}
            if(actor.HeldWeapon){actor.HeldWeapon.sortingLayerName=RoomVisualSorting.World;actor.HeldWeapon.sortingOrder=actor.Facing.y>.1f?-1:1;}
            if(clear&&actor.Graphics)
            {
                clear.enabled=actor.Graphics.enabled&&!actor.Graphics.forceRenderingOff;
                clear.sprite=actor.Graphics.sprite;clear.flipX=actor.Graphics.flipX;clear.flipY=actor.Graphics.flipY;clear.color=actor.Graphics.color;
                clear.sortingLayerName=RoomVisualSorting.World;clear.sortingOrder=20;
            }
        }
    }
}
