using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Geometry3d;
using TSM = Tekla.Structures.Model;
using TSD = Tekla.Structures.Drawing;
using Tekla.Structures.Model;
using Tekla.Structures.Solid;

namespace AutoDimPurlin
{
    internal class SecondaryPart
    {
        // Dung sai góc 1 độ (sin 1° ≈ 0.01745) cho việc xác định Rotation
        private const double AngleTolerance = 0.0175;

        internal string PositionNumber { get; }
        internal bool HasHole { get; }
        internal PartPosition? PartPosition { get; }          // chỉ có giá trị với thép I, còn lại = null
        internal VerticalPostion VerticalPostion { get; }
        internal HorizontalPosition HorizontalPosition { get; }
        internal Rotation Rotation { get; }
        internal bool IsSeat { get; }
        internal List<Point> SolidPointGlobal { get; }
        internal List<Point> SolidPointOnMainPart { get; }
        internal List<Point> SolidPointsInView { get; }
        internal List<Point> BoltPointInView { get; }

        private readonly TSM.Part part;
        private readonly TSM.Part mainPart;
        private readonly MainPartInfo mainInfo;

        // Dùng khi chỉ xử lý 1-2 part
        internal SecondaryPart(TSM.Part part, TSM.Part mainPart, TSD.View view)
            : this(part, new MainPartInfo(mainPart), view)
        {

        }

        // Dùng khi xử lý nhiều part cùng 1 main part: tạo MainPartInfo 1 lần rồi truyền vào
        internal SecondaryPart(TSM.Part part, MainPartInfo mainInfo, TSD.View view)
        {
            this.part = part;
            this.mainPart = mainInfo.Part;
            this.mainInfo = mainInfo;

            // GetSolid / BoltPositions / GetCoordinateSystem đều trả về theo work plane hiện hành
            // => ép về global trong lúc đọc dữ liệu, xong tự trả lại như cũ
            using (new GlobalWorkPlane())
            {
                this.PositionNumber = this.part.GetPartMark();

                List<BoltGroup> bolts = this.GetBoltGroups();
                this.HasHole = bolts.Count > 0;

                this.SolidPointGlobal = GeometryHelper.GetSolidPoints(this.part);
                this.SolidPointOnMainPart = GeometryHelper.Transform(this.SolidPointGlobal, mainInfo.ToLocal);

                Matrix toView = MatrixFactory.ToCoordinateSystem(view.DisplayCoordinateSystem);
                this.SolidPointsInView = GeometryHelper.Transform(this.SolidPointGlobal, toView);
                this.BoltPointInView = GeometryHelper.Transform(this.GetBoltPointsGlobal(bolts), toView);

                this.PartPosition = this.GetPartPosition();
                this.VerticalPostion = this.GetVerticalPosition(toView);
                this.HorizontalPosition = this.GetHorizontalPosition(toView);
                this.Rotation = this.GetRotation();
                this.IsSeat = this.CheckSeat(bolts);
            }
        }

        // ---------- Bulong ----------

        private List<BoltGroup> GetBoltGroups()
        {
            var result = new List<BoltGroup>();
            ModelObjectEnumerator en = this.part.GetBolts();
            while (en.MoveNext())
            {
                BoltGroup bg = en.Current as BoltGroup;
                if (bg != null) result.Add(bg);
            }
            return result;
        }

        // Lấy tâm từng con bulong (global)
        private List<Point> GetBoltPointsGlobal(List<BoltGroup> bolts)
        {
            var result = new List<Point>();
            foreach (BoltGroup bg in bolts)
            {
                foreach (object o in bg.BoltPositions)
                {
                    Point p = o as Point;
                    if (p != null) result.Add(new Point(p));
                }
            }
            return result;
        }

        // ---------- Vị trí trên thép I (chỉ xử lý thép I) ----------

        private PartPosition? GetPartPosition()
        {
            if (this.SolidPointOnMainPart.Count == 0) return null;

            Point center = GeometryHelper.GetBoundingCenter(this.SolidPointOnMainPart);

            // Khoảng cách từ tâm part tới tâm tiết diện theo phương chiều cao
            double offset = Math.Abs(MainPartInfo.HeightCoord(center) - this.mainInfo.HeightCenter);

            // Vùng bụng = nằm giữa 2 mặt trong của cánh
            double webHalfHeight = this.mainInfo.Height / 2.0 - this.mainInfo.FlangeThickness;

            return offset < webHalfHeight ? AutoDimPurlin.PartPosition.OnWeb : AutoDimPurlin.PartPosition.OnFlange;
        }

        // ---------- Trên/dưới, trái/phải so với tâm main part (tọa độ view) ----------

        private VerticalPostion GetVerticalPosition(Matrix toView)
        {
            Point partCenter = GeometryHelper.GetBoundingCenter(this.SolidPointsInView);
            Point mainCenter = this.mainInfo.GetCenterInView(toView);
            return partCenter.Y >= mainCenter.Y ? VerticalPostion.Upper : VerticalPostion.Under;
        }

        private HorizontalPosition GetHorizontalPosition(Matrix toView)
        {
            Point partCenter = GeometryHelper.GetBoundingCenter(this.SolidPointsInView);
            Point mainCenter = this.mainInfo.GetCenterInView(toView);
            return partCenter.X >= mainCenter.X ? HorizontalPosition.Right : HorizontalPosition.Left;
        }

        // ---------- Góc xoay theo global ----------

        private Rotation GetRotation()
        {
            // Tekla CoordinateSystem chỉ có AxisX và AxisY, trục Z = X x Y
            CoordinateSystem cs = this.part.GetCoordinateSystem();
            Vector partZ = cs.AxisX.Cross(cs.AxisY);
            partZ.Normalize();

            // Thành phần của trục Z part theo hệ tọa độ của main part
            double x = Vector.Dot(partZ, this.mainInfo.AxisX);
            double y = Vector.Dot(partZ, this.mainInfo.AxisY);
            double z = Vector.Dot(partZ, this.mainInfo.AxisZ);

            bool zeroX = Math.Abs(x) < AngleTolerance;
            bool zeroY = Math.Abs(y) < AngleTolerance;
            bool zeroZ = Math.Abs(z) < AngleTolerance;
            int zeroCount = (zeroX ? 1 : 0) + (zeroY ? 1 : 0) + (zeroZ ? 1 : 0);

            // 2 thành phần = 0: trục Z của part song song 1 trục của main part
            if (zeroCount == 2)
            {
                if (!zeroX) return Rotation.PerpenX;
                if (!zeroY) return Rotation.PerpenY;
                return Rotation.PerpenZ;
            }

            // 1 thành phần = 0: trục Z của part xiên, nằm trong mặt phẳng vuông góc với trục đó
            if (zeroCount == 1)
            {
                if (zeroX) return Rotation.RotateX;
                if (zeroY) return Rotation.RotateY;
                return Rotation.RotateZ;
            }

            return Rotation.RotateMultiAxis;
        }

        // ---------- Seat ----------
        // Seat = liên kết trực tiếp vào main part VÀ còn liên kết với part khác (ngoài main part và chính nó)

        private bool CheckSeat(List<BoltGroup> bolts)
        {
            HashSet<Guid> linked = this.GetLinkedPartIds(bolts);
            Guid self = this.part.Identifier.GUID;

            bool linkedToMain = linked.Contains(this.mainInfo.Id);
            bool linkedToOther = linked.Any(g => g != this.mainInfo.Id && g != self);

            return linkedToMain && linkedToOther;
        }

        private HashSet<Guid> GetLinkedPartIds(List<BoltGroup> bolts)
        {
            var ids = new HashSet<Guid>();

            // Liên kết qua mối hàn
            ModelObjectEnumerator welds = this.part.GetWelds();
            while (welds.MoveNext())
            {
                Weld weld = welds.Current as Weld;
                if (weld == null) continue;
                AddId(ids, weld.MainObject);
                AddId(ids, weld.SecondaryObject);
            }

            // Liên kết qua bulong
            foreach (BoltGroup bg in bolts)
            {
                AddId(ids, bg.PartToBeBolted);
                AddId(ids, bg.PartToBoltTo);
                foreach (object o in bg.OtherPartsToBolt)
                    AddId(ids, o as ModelObject);
            }

            return ids;
        }

        private static void AddId(HashSet<Guid> ids, ModelObject obj)
        {
            if (obj != null) ids.Add(obj.Identifier.GUID);
        }
    }

    // =====================================================================
    // Thông tin main part, tính 1 lần dùng cho tất cả secondary part
    // =====================================================================
    internal sealed class MainPartInfo
    {
        internal TSM.Part Part { get; }
        internal Guid Id { get; }
        internal List<Point> SolidPointGlobal { get; }
        internal Matrix ToLocal { get; }
        internal Vector AxisX { get; }
        internal Vector AxisY { get; }
        internal Vector AxisZ { get; }
        internal double HeightCenter { get; }
        internal double Height { get; }
        internal double FlangeThickness { get; }

        // Phương chiều cao tiết diện thép I trong local của main part.
        // Nếu thực tế chiều cao nằm theo Z thì chỉ cần đổi đúng 1 chỗ này thành p.Z
        internal static double HeightCoord(Point p)
        {
            return p.Y;
        }

        internal MainPartInfo(TSM.Part mainPart)
        {
            using (new GlobalWorkPlane())
            {
                this.Part = mainPart;
                this.Id = mainPart.Identifier.GUID;

                CoordinateSystem cs = mainPart.GetCoordinateSystem();
                this.ToLocal = MatrixFactory.ToCoordinateSystem(cs);

                Vector ax = new Vector(cs.AxisX); ax.Normalize();
                Vector ay = new Vector(cs.AxisY); ay.Normalize();
                Vector az = ax.Cross(ay); az.Normalize();
                this.AxisX = ax;
                this.AxisY = ay;
                this.AxisZ = az;

                this.SolidPointGlobal = GeometryHelper.GetSolidPoints(mainPart);

                List<Point> local = GeometryHelper.Transform(this.SolidPointGlobal, this.ToLocal);
                if (local.Count > 0)
                {
                    double min = local.Min(p => HeightCoord(p));
                    double max = local.Max(p => HeightCoord(p));
                    this.Height = max - min;
                    this.HeightCenter = (max + min) / 2.0;
                }

                double tf = 0;
                mainPart.GetReportProperty("FLANGE_THICKNESS", ref tf);
                this.FlangeThickness = tf;
            }
        }

        // Tâm bounding box của main part trong tọa độ view
        internal Point GetCenterInView(Matrix toView)
        {
            return GeometryHelper.GetBoundingCenter(GeometryHelper.Transform(this.SolidPointGlobal, toView));
        }
    }

    // =====================================================================
    // Hàm hình học dùng chung
    // =====================================================================
    internal static class GeometryHelper
    {
        // Lấy các đỉnh thật của solid (global), loại điểm trùng
        internal static List<Point> GetSolidPoints(TSM.Part part)
        {
            var result = new List<Point>();
            Solid solid = part.GetSolid(Solid.SolidCreationTypeEnum.NORMAL);
            if (solid == null) return result;

            var seen = new HashSet<string>();
            EdgeEnumerator edges = solid.GetEdgeEnumerator();
            while (edges.MoveNext())
            {
                Edge edge = edges.Current as Edge;
                if (edge == null) continue;
                AddUnique(result, seen, edge.StartPoint);
                AddUnique(result, seen, edge.EndPoint);
            }
            return result;
        }

        private static void AddUnique(List<Point> list, HashSet<string> seen, Point p)
        {
            if (p == null) return;
            string key = Math.Round(p.X, 2) + "|" + Math.Round(p.Y, 2) + "|" + Math.Round(p.Z, 2);
            if (seen.Add(key)) list.Add(new Point(p));
        }

        internal static List<Point> Transform(IEnumerable<Point> points, Matrix matrix)
        {
            return points.Select(p => matrix.Transform(p)).ToList();
        }

        // Tâm bounding box (min/max theo từng trục)
        internal static Point GetBoundingCenter(List<Point> points)
        {
            if (points == null || points.Count == 0) return new Point(0, 0, 0);
            return new Point(
                (points.Min(p => p.X) + points.Max(p => p.X)) / 2.0,
                (points.Min(p => p.Y) + points.Max(p => p.Y)) / 2.0,
                (points.Min(p => p.Z) + points.Max(p => p.Z)) / 2.0);
        }
    }

    // =====================================================================
    // Tạm thời đưa work plane về global, Dispose thì trả lại work plane cũ
    // =====================================================================
    internal sealed class GlobalWorkPlane : IDisposable
    {
        private readonly WorkPlaneHandler handler;
        private readonly TransformationPlane previous;

        internal GlobalWorkPlane()
        {
            this.handler = new Model().GetWorkPlaneHandler();
            this.previous = this.handler.GetCurrentTransformationPlane();
            this.handler.SetCurrentTransformationPlane(new TransformationPlane());
        }

        public void Dispose()
        {
            this.handler.SetCurrentTransformationPlane(this.previous);
        }
    }

    // =====================================================================
    // Enums
    // =====================================================================
    enum PartPosition
    {
        OnFlange,
        OnWeb
    }

    enum VerticalPostion
    {
        Upper,
        Under
    }

    enum HorizontalPosition
    {
        Left,
        Right
    }

    enum Rotation
    {
        PerpenX,
        PerpenY,
        PerpenZ,
        RotateX,
        RotateY,
        RotateZ,
        RotateMultiAxis
    }
}
