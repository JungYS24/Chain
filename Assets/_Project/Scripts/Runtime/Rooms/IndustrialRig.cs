using Chain.Core.Rooms;
using UnityEngine;
using Zone = Chain.Core.Rooms.ThanatosJeyaZone;

namespace Chain.Runtime.Rooms
{
    // 동면 시 기존 렌더러를 새 배치에 맞춰 재사용한다.
    internal sealed class IndustrialRig
    {
        private readonly Transform _parent;
        private readonly Sprite _pixel;
        private readonly System.Collections.Generic.List<SpriteRenderer> _parts = new System.Collections.Generic.List<SpriteRenderer>();
        private int _index;
        private static readonly Color Gold = new Color(1,.67f,.19f);
        private static readonly Color Alloy = new Color(.24f,.36f,.41f);
        private static readonly Color Void = new Color(.025f,.052f,.074f);
        private static readonly Color Rim = new Color(.54f,.8f,.78f);

        public IndustrialRig(Transform parent,Sprite pixel)
        {
            _parent=parent;
            _pixel=pixel;
        }

        private void Plate(float x,float y,float w,float h,Color color,int layer,float angle=0)
        {
            if (_index==_parts.Count)
            {
                var sprite=new GameObject("Frame").AddComponent<SpriteRenderer>();
                sprite.sprite=_pixel;
                sprite.transform.SetParent(_parent,false);
                _parts.Add(sprite);
            }
            var r=_parts[_index++];
            r.enabled=true;
            r.color=color;
            r.sortingOrder=layer;
            r.transform.SetPositionAndRotation(new Vector3(x,y,0),Quaternion.Euler(0,0,angle));
            r.transform.localScale=new Vector3(w,h,1);
        }

        private void Bar(float left,float right,float y)
        {
            float mid=(left+right)/2;
            Plate(mid,y,right-left+.25f,.17f,Void,2);
            Plate(mid,y,right-left,.083f,Gold,3);
            for (int d=-1;d<=1;d+=2)
            {
                float x=d<0 ? left : right;
                Plate(x,y,.135f,.26f,Gold,3);
                Plate(x,(12+y)/2,.052f,12-y,Alloy,-1);
                Plate(x,y+.19f,.28f,.065f,Alloy,2);
            }
        }

        public void Sync(Zone zone)
        {
            _index=0;
            foreach (var f in zone.Frames)
            {
                float mid=(f.Foot+f.Crown)/2;
                float height=f.Crown-f.Foot;
                Plate(f.Cable,mid,1.47f,height,Void,-2);
                for (int d=-1;d<=1;d+=2)
                {
                    Plate(f.Cable+d*.68f,mid,.085f,height,Alloy,-1);
                    for (int j=0;j<5;j++)
                        Plate(f.Cable+d*.42f,f.Foot+height*(j+.55f)/5,.45f,.044f,Alloy,-1,35*d);
                }
                Plate(f.Cable,mid,.075f,height,Gold,1);
                Plate(f.Cable,f.Foot+.14f,.28f,.17f,Gold,1);
                Bar(f.Left,f.Right,f.Crown);
                if (f.LowBar) Bar(f.LowLeft,f.LowRight,ClimbingFrame.LowHeight);
            }
            foreach (var b in zone.Blocks)
            {
                float mid=(b.Left+b.Right)/2, width=b.Right-b.Left;
                if (Mathf.Abs(b.Bottom-1-ClimbingFrame.Clearance)<.01f)
                {
                    Plate(mid,1.4f,width,.8f,Void,-1);
                    Plate(mid,b.Bottom+.035f,width,.07f,Alloy,2);
                    for (int d=-1;d<=1;d+=2)
                    {
                        float x=mid+d*(width/2-.24f);
                        Plate(x,1.52f,.34f,.07f,Rim,1);
                        Plate(x,1.32f,.23f,.07f,Rim,1);
                    }
                }
                if (b.Bottom<2 || b.Top-b.Bottom>.4f) continue;
                Plate(mid,b.Bottom+.08f,width,.085f,Alloy,2);
                for (int d=-1;d<=1;d+=2)
                {
                    float x=mid+d*(width/2-.15f);
                    Plate(x,b.Top-.155f,.09f,.09f,Rim,2);
                    Plate(x-d*.26f,b.Bottom-.28f,.78f,.11f,Alloy,-1,d*45);
                }
            }
            for (int i=_index;i<_parts.Count;i++) _parts[i].enabled=false;
        }
    }
}
