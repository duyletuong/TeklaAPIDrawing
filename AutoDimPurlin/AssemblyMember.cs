using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tekla.Structures.Model;
using TSD = Tekla.Structures.Drawing;
using TSM = Tekla.Structures.Model;

namespace AutoDimPurlin
{
    internal class AssemblyMember
    {
        internal MainPartInfo MainInfo { get; }
        internal TSD.View View { get; }
        internal List<SecondaryPart> Secondaries { get; } = new List<SecondaryPart>();

        private readonly Assembly assembly;

        internal AssemblyMember(Assembly assembly, TSD.View view)
        {
            this.assembly = assembly;
            this.View = view;

            TSM.Part mainPart = assembly.GetMainPart() as TSM.Part;
            if (mainPart == null) return;

            // Tính 1 lần, dùng chung cho mọi secondary
            this.MainInfo = new MainPartInfo(mainPart);

            this.GetSecondaries();
        }

        private void GetSecondaries()
        {
            ArrayList secondaries = this.assembly.GetSecondaries();
            if (secondaries == null) return;

            foreach (object item in secondaries)
            {
                if (item is TSM.Part part)
                {
                    this.Secondaries.Add(new SecondaryPart(part, this.MainInfo, this.View));
                }
            }
        }
    }
}

