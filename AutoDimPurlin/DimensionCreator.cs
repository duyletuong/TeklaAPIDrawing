using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Drawing;

namespace AutoDimPurlin
{
    internal class DimensionCreator
    {
        private View View;

        internal DimensionCreator(View view)
        {
            this.View = view;
        }

        internal StraightDimensionSet CreateDim(DimensionInfo dimensionInfo)
        {
            StraightDimensionSetHandler straightDimensionSetHandler = new StraightDimensionSetHandler();
            return straightDimensionSetHandler.CreateDimensionSet(
                View,
                dimensionInfo.PointList,
                dimensionInfo.Vector,
                dimensionInfo.Distance,
                GetDimensionAttirbute()
                );
        }

        private StraightDimensionSet.StraightDimensionSetAttributes GetDimensionAttirbute()
        {
            StraightDimensionSet.StraightDimensionSetAttributes straightDimensionAttributes = new StraightDimensionSet.StraightDimensionSetAttributes();
            straightDimensionAttributes.LoadAttributes("standard");

            return straightDimensionAttributes;
        }
    }
}
