using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Drawing;
using TSG = Tekla.Structures.Geometry3d;

namespace AutoDimPurlin
{
    internal class DimensionInfoCompute
    {
        // Khoảng cách từ đường dim tới biên main part (đơn vị Tekla Drawing, chỉnh theo bản vẽ)
        private const double DimDistance = 10.0;

        // Hai điểm cách nhau dưới giá trị này coi là trùng (mm)
        private const double MergeTolerance = 0.5;

        internal AssemblyMember AssemblyMember;

        // Biên của main part trong tọa độ view, tính 1 lần
        private readonly double mainMinX, mainMaxX, mainMinY, mainMaxY;

        internal DimensionInfoCompute(AssemblyMember assemblyMember)
        {
            this.AssemblyMember = assemblyMember;

            if (assemblyMember == null || assemblyMember.MainInfo == null) return;

            Matrix toView = MatrixFactory.ToCoordinateSystem(assemblyMember.View.DisplayCoordinateSystem);
            List<Point> mainInView = GeometryHelper.Transform(assemblyMember.MainInfo.SolidPointGlobal, toView);

            if (mainInView.Count > 0)
            {
                this.mainMinX = mainInView.Min(p => p.X);
                this.mainMaxX = mainInView.Max(p => p.X);
                this.mainMinY = mainInView.Min(p => p.Y);
                this.mainMaxY = mainInView.Max(p => p.Y);
            }
        }

        internal DimensionInfo GetUpDimInfo()
        {
            PointList points = new PointList();

            if (AssemblyMember.View.ViewType == View.ViewTypes.FrontView)
            {
                var upPart = AssemblyMember.Secondaries.Where(s =>
                    s.PartPosition == PartPosition.OnFlange &&
                    s.VerticalPostion == VerticalPostion.Upper);

                foreach (var seconPart in upPart)
                {
                    if (seconPart.Rotation == Rotation.PerpenZ || seconPart.Rotation == Rotation.PerpenX)
                    {
                        List<Point> listPoints = SelectMinX(seconPart.SolidPointsInView);
                        points.AddRange(ListToPointList(listPoints));
                    }
                }
            }

            // Điểm đầu: mép trái ngoài cùng của main part, nằm trên cạnh trên main part
            Point startPoint = new Point(this.mainMinX, this.mainMaxY, 0);

            return new DimensionInfo(
                this.BuildPointListWithStart(points, startPoint),
                new Vector(0, 1, 0),
                DimDistance * AssemblyMember.View.Attributes.Scale);
        }

        // Đặt startPoint lên đầu, các điểm còn lại sắp theo X, bỏ điểm trùng
        private PointList BuildPointListWithStart(PointList points, Point startPoint)
        {
            PointList result = new PointList();
            result.Add(startPoint);

            double lastX = startPoint.X;
            foreach (Point p in points.Cast<Point>().OrderBy(p => p.X))
            {
                // Bỏ điểm trùng hoặc nằm sát điểm trước đó
                if (p.X - lastX <= MergeTolerance) continue;

                result.Add(new Point(p.X, startPoint.Y, 0));
                lastX = p.X;
            }

            return result;
        }

        internal DimensionInfo GetDownDimInfo()
        {
            return null;
        }

        private PointList ListToPointList(List<Point> points)
        {
            PointList pointList = new PointList();
            foreach (var item in points)
            {
                pointList.Add(item);
            }

            return pointList;
        }

        private List<TSG.Point> SelectMinX(List<TSG.Point> points)
        {
            //Tạo danh sách kết quả
            List<TSG.Point> result = new List<Point>();

            double minX = FindMinX(points);

            //Lọc ra các điểm có X bằng X nhỏ nhất
            result = points.Where(p => p.X == minX).ToList();

            return result;
        }

        private List<TSG.Point> SelectMaxX(List<TSG.Point> points)
        {
            //Tạo danh sách kết quả
            List<TSG.Point> result = new List<Point>();

            double maxX = FindMaxX(points);

            //Lọc ra các điểm có X bằng X lớn nhất
            result = points.Where(p => p.X == maxX).ToList();

            return result;
        }

        private List<TSG.Point> SelectMinY(List<TSG.Point> points)
        {
            //Tạo danh sách kết quả
            List<TSG.Point> result = new List<Point>();

            double minY = FindMinY(points);

            //Lọc ra các điểm có X bằng X lớn nhất
            result = points.Where(p => p.Y == minY).ToList();

            return result;
        }

        private List<TSG.Point> SelectMaxY(List<TSG.Point> points)
        {
            //Tạo danh sách kết quả
            List<TSG.Point> result = new List<Point>();

            double maxY = FindMaxY(points);

            //Lọc ra các điểm có X bằng X lớn nhất
            result = points.Where(p => p.Y == maxY).ToList();

            return result;
        }

        private double FindMinX(List<TSG.Point> points)
        {
            return points.Min(p => p.X);
        }

        private double FindMaxX(List<TSG.Point> points)
        {
            return points.Max(p => p.X);
        }

        private double FindMinY(List<TSG.Point> points)
        {
            return points.Min(p => p.Y);
        }

        private double FindMaxY(List<TSG.Point> points)
        {
            return points.Max(p => p.Y);
        }
    }
}
