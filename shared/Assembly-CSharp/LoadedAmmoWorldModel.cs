using UnityEngine;

public class LoadedAmmoWorldModel : MonoBehaviour, IClientComponent, IItemWorldModel
{
	public SwapAmmo.AmmoSetup[] Setups;
}
