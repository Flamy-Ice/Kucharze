using System;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Creates a temporary peer only when an explicit automated interaction/contact probe asks for it.
    public static class RestaurantProbePlayers
    {
        public static RestaurantCarrier[] EnsurePair()
        {
            var actors=EnsureContextPair().Select(player=>player.GetComponent<RestaurantCarrier>()).ToArray();
            if(actors.Any(actor=>actor==null)) throw new InvalidOperationException("The restaurant probe requires configured carriers.");
            return actors;
        }
        public static PlayerContext[] EnsureContextPair()
        {
            var actors=UnityEngine.Object.FindObjectsByType<PlayerContext>().OrderBy(actor=>actor.name).ToArray();
            if(actors.Length==1)
            {
                var peer=UnityEngine.Object.Instantiate(actors[0].gameObject,actors[0].transform.position+Vector3.right*4,Quaternion.identity);
                peer.name="ZZZ Automated Probe Peer";
                actors=new[]{actors[0],peer.GetComponent<PlayerContext>()};
            }
            if(actors.Length!=2) throw new InvalidOperationException("The explicit probe requires one authoring actor and one temporary peer.");
            return actors;
        }
    }
}