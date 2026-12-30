// Rimputers-SK, local 1.7 port of the water cooling component.
// Original gameplay: joeyjoejoeshabidoo. Hardcore SK conversion: TheLoneTec.
// https://github.com/TheLoneTec/Rimputers-SK
using System.Reflection;
using DubsBadHygiene;
using RimWorld;
using Verse;

[assembly: AssemblyVersion("1.7.0.0")]
namespace Rimputers
{
    public sealed class CompProperties_WaterConsumer : CompProperties
    {
        public float waterPerTick;
        public CompProperties_WaterConsumer() : base(typeof(CompWaterConsumer)) { }
    }

    // Only the two water-cooled computers use this subclass.
    // Other facilities, including other mods' facilities, keep their original code.
    public sealed class CompCooledFacility : CompFacility
    {
        private CompWaterConsumer cooling;
        public override bool CanBeActive
        {
            get
            {
                if (!parent.Spawned || !base.CanBeActive) return false;
                cooling ??= parent.GetComp<CompWaterConsumer>();
                return cooling != null && cooling.Cooled;
            }
        }
    }

    public sealed class CompWaterConsumer : ThingComp
    {
        private CompPipe pipe;
        private CompPowerTrader power;
        public bool Cooled { get; private set; }
        private float Flow => ((CompProperties_WaterConsumer)props).waterPerTick;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Cooled = false;
            pipe = parent.GetComp<CompPipe>();
            power = parent.GetComp<CompPowerTrader>();
        }

        public override void CompTick()
        {
            base.CompTick();
            Cooled = false;
            if (power == null || !power.PowerOn || pipe == null || !parent.Spawned) return;
            var network = pipe.pipeNet;
            // DBH checks availability while withdrawing. Only grant a bonus if it succeeded.
            Cooled = network != null && network.PullWater(Flow, out _);
        }

        public override string CompInspectStringExtra()
        {
            string info = "RimputersSK.CoolingRate".Translate((Flow * 60f).ToString("0.##"));
            if (parent.Spawned && power != null && power.PowerOn && !Cooled)
                info += "\n" + "RimputersSK.NoCooling".Translate().ToString();
            return info;
        }
    }
}
