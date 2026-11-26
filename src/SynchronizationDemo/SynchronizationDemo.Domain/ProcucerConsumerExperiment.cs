namespace SynchronizationDemo.Domain
{
    public class ProcucerConsumerExperiment
    {
        private const int BufferSize = 4; // grandezza della tavola in cui mettere i piatti con il cibo
        private const int NProcucers = 2; // numero di produttori
        private const int NConsumers = 2; // numero di consumatori

        private const int NumeroRichieste = 20; // numero di richieste da soddisfare
        // mi serve una struttura dati per posizionare i prodotti creati e consumati dai thread

        private const int stopExecution = -1; // valore che indica la fine dell'esecuzione
        public void Run()
        {

            Queue<int> buffer = new();

            var spaziDisponibili = new SemaphoreSlim(BufferSize, BufferSize);
            var elementiDisponibili = new SemaphoreSlim(0, BufferSize);
            var accessoTavola = new SemaphoreSlim(1, 1);

            Thread[] produttori = new Thread[NProcucers];
            Thread[] consumatori = new Thread[NConsumers];

            int nextId = 0;
            int articoliConsumati = 0;
            int articoliProdotti = 0;

            //TODO: implementazione dei metodi per produrre e consumare



            for (int i = 0; i < NProcucers; i++)
            {
                int id = i + 1;
                // gli array sono indicizzati da 0; l'id del thread parte da 1
                produttori[i] = new Thread(() => ProduceSomeProduct(
                    id,
                    buffer,
                    spaziDisponibili,
                    elementiDisponibili,
                    accessoTavola,
                    ref nextId,
                    ref articoliProdotti
                    ));
                produttori[i].Start();
            }
            for (int i = 0; i < NConsumers; i++)
            {
                int id = i + 1;
                // i corrisponde all'id del thread corrente
                consumatori[i] = new Thread(() => ConsumeSomeProduct(
                    id,
                    buffer,
                    spaziDisponibili,
                    elementiDisponibili,
                    accessoTavola,
                    ref nextId,
                    ref articoliConsumati
                    ));
                consumatori[i].Start();
            }

            foreach (Thread produttore in produttori)
            {
                produttore.Join();
            }

            for (int i = 0; i < NConsumers; i++)
            {
                spaziDisponibili.Wait();
                accessoTavola.Wait();

                try
                {
                    buffer.Enqueue(stopExecution);
                    Console.WriteLine("MAIN THREAD: ho inserito una guardia/sentinella.");
                }
                finally
                {
                    accessoTavola.Release();
                }
                //risveglio il consumatore che attende un elemento da consumare
                elementiDisponibili.Release();
            }


            foreach (Thread consumatore in consumatori)
            {
                consumatore.Join();
            }

            Console.WriteLine("Final result:\n");
            Console.WriteLine($"Articoli prodotti: {articoliProdotti}");
            Console.WriteLine($"Articoli consumati: {articoliConsumati}");
        }


        void ConsumeSomeProduct(
            int id,
            Queue<int> buffer,
            SemaphoreSlim spaziDisponibili,
            SemaphoreSlim elementiDisponibili,
            SemaphoreSlim accessoTavola,
            ref int nextId,
            ref int articoliConsumati
            )
        {
            while (true)
            {
                elementiDisponibili.Wait();
                accessoTavola.Wait();
                try
                {

                    int foodItem = buffer.Dequeue();
                    Console.WriteLine($"Consumatore {id} ha consumato l'item {foodItem}. Buffer size: {buffer.Count}");

                    if (foodItem == stopExecution)
                    {
                        spaziDisponibili.Release();
                        return;
                    }

                    Interlocked.Increment(ref articoliConsumati);
                }
                finally
                {
                    accessoTavola.Release();
                }

                spaziDisponibili.Release();
                Thread.Sleep(Random.Shared.Next(100, 250));

                Console.WriteLine($"Consumatore {id} ha consumato l'item {nextId}. Buffer size: {buffer.Count}");
            }
        }

        private void ProduceSomeProduct(int id, Queue<int> buffer, SemaphoreSlim spaziDisponibili, SemaphoreSlim elementiDisponibili, SemaphoreSlim accessoTavola, ref int nextId, ref int articoliProdotti)
        {
            while (true)
            {
                if (Interlocked.Increment(ref articoliProdotti) > NumeroRichieste)
                {
                    Interlocked.Decrement(ref articoliProdotti);
                    return;
                }

                int foodItem = Interlocked.Increment(ref nextId); // per evitare duplicati tra produttori
                spaziDisponibili.Wait();
                try
                {
                    try
                    {
                        accessoTavola.Wait();
                        buffer.Enqueue(foodItem);
                        Console.WriteLine($"Produttore {id} ha prodotto l'item {foodItem}. Buffer size: {buffer.Count}");
                    }
                    finally
                    {
                        accessoTavola.Release();
                    }
                }
                catch
                {
                    spaziDisponibili.Release();
                }
                elementiDisponibili.Release();
                Thread.Sleep(Random.Shared.Next(100, 250));
            }
        }

    }
}
