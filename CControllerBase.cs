using LabaPYAT;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Shapes;

namespace LabaPYAT
{
    public abstract class CControllerBase
    {
        protected List<CCollectable> objects = new List<CCollectable>();
        protected Random rng = new Random();

        // События сцены (Лаба 5)
        public event SceneEvent? addObject;
        public event SceneEvent? removeObject;

        public int ObjectCount => objects.Count;

        public virtual void AddActiveEffect(ActiveEffect e) { }
        public abstract void Update(double dt);

        protected void OnAddObject(Ellipse sprite)
        {
            addObject?.Invoke(this, new CControllerEventArgs(sprite));
        }

        protected void OnRemoveObject(Ellipse? sprite, string msg = "")
        {
            removeObject?.Invoke(this, new CControllerEventArgs(sprite) { Msg = msg });
        }

        public string? TryHandleClick(CPlayer player, Point mousePosition)
        {
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i].OnClick(player, this, mousePosition))
                {
                    string sound = objects[i].SoundName ?? "hit.wav";
                    string msg = objects[i].CollectMessage;
                    OnRemoveObject(objects[i].Sprite, msg);
                    objects.RemoveAt(i);
                    return sound;
                }
            }
            return null;
        }

        protected void AddObject(CCollectable c)
        {
            objects.Add(c);
            OnAddObject(c.Sprite);
        }

        public void ClearAll()
        {
            foreach (var o in objects)
                OnRemoveObject(o.Sprite, "");
            objects.Clear();
        }
    }
}