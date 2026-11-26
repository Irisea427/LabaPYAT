using LabaPYAT;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LabaPYAT
{
    public class CNormalEnemy : CEnemy
    {
        public CNormalEnemy(CEnemyTemplate template, int stageLevel)
            : base(template, stageLevel) { }
    }
}