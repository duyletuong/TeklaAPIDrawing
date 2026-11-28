using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Drawing;
using Tekla.Structures.Geometry3d;

namespace AutoDimPurlin
{
    internal class DimensionInfo
    {
        internal PointList PointList { get; }
        internal Vector Vector { get; }
        internal double Distance {  get; }

        internal DimensionInfo(PointList pointList, Vector vector, double distance) 
        {
            this.PointList = pointList;
            this.Vector = vector;
            this.Distance = distance;
        }
    }
}
