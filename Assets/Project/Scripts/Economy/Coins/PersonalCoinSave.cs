using System;
using System.IO;
using UnityEngine;

namespace ModularMovement
{
    // Saves the local player's coin balance and the last credited round together.
    public static class PersonalCoinSave
    {
        [Serializable]
        private sealed class Balance
        {
            public int coins;
            public string lastRound;
        }

        private static Balance balance;
        public static event Action<int> Changed;
        public static string FilePath => Path.Combine(Application.persistentDataPath, "coins.json");
        public static int Coins => GetBalance().coins;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            balance = null;
            Changed = null;
        }

        public static bool Credit(string round, int amount)
        {
            var current = GetBalance();
            if (string.IsNullOrEmpty(round) || round == current.lastRound
                || amount <= 0 || amount > int.MaxValue - current.coins) return false;
            var next = new Balance { coins = current.coins + amount, lastRound = round };
            if (!Write(next)) return false;
            balance = next;
            Changed?.Invoke(next.coins);
            return true;
        }

        private static Balance GetBalance()
        {
            if (balance != null) return balance;
            try
            {
                if (File.Exists(FilePath))
                {
                    balance = JsonUtility.FromJson<Balance>(File.ReadAllText(FilePath));
                    if (balance != null && balance.coins >= 0) return balance;
                    throw new InvalidDataException("Invalid coin balance.");
                }
                balance = new Balance();
                Write(balance);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning("Could not read the personal coin balance: " + error.Message);
                balance = new Balance();
            }
            return balance;
        }

        private static bool Write(Balance value)
        {
            string path = FilePath;
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(pending, JsonUtility.ToJson(value, true));
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save the personal coin balance: " + error.Message);
                return false;
            }
        }
    }
}
