using ECommons.DalamudServices;
using ECommons.Hooks;
using ECommons.Logging;
using Splatoon.SplatoonScripting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoRetainer
{
    public class VentureOverrideTest : SplatoonScript
    {
        public override HashSet<uint> ValidTerritories => new();

        public override void OnEnable()
        {
            Svc.PluginInterface.GetIpcSubscriber<string, object>("AutoRetainer.OnSendRetainerToVenture").Subscribe(OnRetainerSend);
        }

        public override void OnDisable()
        {
            Svc.PluginInterface.GetIpcSubscriber<string, object>("AutoRetainer.OnSendRetainerToVenture").Unsubscribe(OnRetainerSend);
        }

        void OnRetainerSend(string name)
        {
            DuoLog.Information($"{name} 即将被派去探险！");
            var randomVenture = (uint)new Random().Next(1, 27);
            Svc.PluginInterface.GetIpcSubscriber<uint, object>("AutoRetainer.SetVenture").InvokeAction(randomVenture);
        }
    }
}
