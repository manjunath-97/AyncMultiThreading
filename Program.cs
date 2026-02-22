using System.Diagnostics.Contracts;

namespace AsyncMultiThreading
{
    public class AsyncMultiThreading
    {
        private static readonly object _gate = new();
        private static readonly SemaphoreSlim slim = new(1,1);//async version of lock
        static int counter = 0;
        public async static Task Main(string[] args)
        {
            /*
             
            DeadLock().Wait();

            result :
            Before Timer starts! : 2
            Timer stopped! : 5
            working same as await DeadLock();
            */

            /*
            RaceCondition();

            random value without lock,
            with lock 10000

            */


            //StarveThreadPool();

            /*Prints same thread id, working on same thread*/
            //await FakeAsyncCPU();

            //Multiple thread IDs
            //Task.Run can be awaited we can use async/await when doing Task.Run()
            //  await RealCpuParallel();


            ///Day 4
            /*
              Observations with lock :
              1. Value correctly updating to 9999, if the bound given for Parallel.For is 1,10000 with initial value of counter 0;
             
                without lock : 4562 random values
             */
            //await ControlledLockingFn();

            //With Interlocked.Increment(ref variable); the vairbale was locked and the result was 10000
            //await InterlockedUse();

            //await AsyncLockSemaphoreSlim();
            //await CheckinWhenAll();

            //            await TestTaskWhenAll();
            // ParallelismWithoutSelfHarm();


            /*Day 5
             */
            //HighAllocationLoop();

            await RunPressure();
        }

        #region day1-day3
        /*
            Observations.
            1. Different thread IDs. 
            2. Return type for async methods should always by Task or Task<T> only, events can have void.
            3. when doing asyn/await whole call stack should be async/await?
         */
        private static async Task DemoAsync()
        {
            Console.WriteLine($"Current Thread : {Thread.CurrentThread.ManagedThreadId}");
            Console.WriteLine("Waiting on delay!");
            await Task.Delay(500);
            Console.WriteLine($"Current Thread : {Thread.CurrentThread.ManagedThreadId}");
        }

        /*
            Same thread ID always. 
         */
        private static void FakeAsync()
        {
            for(int i = 0;i<5;i++)
            {
                Console.WriteLine($"Thread at {i} : {Thread.CurrentThread.ManagedThreadId}");
                Thread.Sleep(1000);
            }
        }

        /*
            Observations.
            Different thread IDs, different order of lines.
         */
        private static void RealMultiThreading()
        {

            Parallel.For(0, 5, (i) => { Console.WriteLine($"Index : {i}, ThreadID : {Thread.CurrentThread.ManagedThreadId}"); });
        }

        /*
            different thread IDs(2,8,6,9), some same.
         */
        private static async Task IoBoundAsync()
        {
            Console.WriteLine($"Before IO : {Thread.CurrentThread.ManagedThreadId}");
            await Task.Delay(500);
            Console.WriteLine($"End of IO : {Thread.CurrentThread.ManagedThreadId}");
        }


        private async static Task DeadLock()
        {
            Console.WriteLine($"Before Timer starts! : {Thread.CurrentThread.ManagedThreadId}");
            await Task.Delay(1000);
            Console.WriteLine($"Timer stopped! : {Thread.CurrentThread.ManagedThreadId}");
        }

        private static void RaceCondition()
        {
            Object _lock = new object();

            int counter = 0;
            Parallel.For(0, 10000, (i) =>
            {
                lock (_lock)
                {
                    counter++;
                }
            });

            Console.WriteLine(counter);
        }

        public static void StarveThreadPool()
        {
            for(int i = 0;i<100;i++)
            {
                Task.Run(() =>
                {
                    Thread.Sleep(5000);
                });
            }
        }

        public static async Task FakeAsyncCPU()
        {
            for (int i = 0; i<5;i++)
            {
                Thread.SpinWait(50_00_000);
                Console.WriteLine($"Current thread : {Thread.CurrentThread.ManagedThreadId}");
            }
        }

        static async Task RealCpuParallel()
        {
            await Task.Run(() =>
            {
                Parallel.For(0, Environment.ProcessorCount, _ =>
                {

                    Thread.SpinWait(50_00_000);
                    Console.WriteLine($"Current thread : {Thread.CurrentThread.ManagedThreadId}");
                });
            });
        }
        #endregion

        #region day4
        //using lock in parallelism

        public static async Task ControlledLockingFn()
        {
            int counter = 0;
            await Task.Run(() =>
            {
                Parallel.For(1, 10000, (i) =>
                {
                    lock(_gate)
                    {
                        counter++;
                    }
                });

            });
            Console.WriteLine($"Counter value with lock : {counter}");
        }

        public static async Task InterlockedUse()
        {
            int couner = 0;

            await Task.Run(() =>
            {

                Parallel.For(0, 10000, (i) =>
                {
                    Interlocked.Increment(ref couner);
                });
            });

            Console.WriteLine($"Counter value with interlocked :{couner}");
        }

        public static async Task AsyncLockSemaphoreSlim()
        {

            await slim.WaitAsync();

            try
            {
                await Task.Delay(1000);
                Console.WriteLine("Semaphore slim syntax");
            }
            finally
            {
                slim.Release();
            }
        }

        //checking parallism
        public static async Task WorkAsync(int id)
        {
            Console.WriteLine($"Start {id}");
            await Task.Delay(2000);
            Console.WriteLine($"End {id}");
        }

        public static async Task CheckinWhenAll()
        {
            var tasks = new List<Task>
            {
                WorkAsync(1),
                WorkAsync(2),
                WorkAsync(3)
            };

            await Task.WhenAll(tasks);
        }

        #endregion

        #region day4

        public async static Task TestTaskWhenAll()
        {
            List<int> items = new List<int>();
            for(int i = 0;i< 10; i++)
            {
                items.Add(i);
            }

            SemaphoreSlim sm = new SemaphoreSlim(4);

            await Task.WhenAll(items.Select(async(item)=> 
            {
                await sm.WaitAsync();

                try
                {
                    await ProcessAsync(item);
                }
                finally {
                    sm.Release(); 
                }

            }));
            Console.WriteLine(counter);
        }

        public static async Task ProcessAsync(int id)
        {
            Console.WriteLine($"Processing {id} with {Thread.CurrentThread.ManagedThreadId}");
            await Task.Delay(1000);
            counter++;
            Console.WriteLine($"Processed {id} with {Thread.CurrentThread.ManagedThreadId}");
        }

        public static void ParallelismWithoutSelfHarm()
        {
            List<int> items = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                items.Add(i);
            }

            Parallel.ForEach(items, new ParallelOptions { MaxDegreeOfParallelism = 4 }, Process);

            Console.WriteLine(counter);
        }

        public static void Process(int id)
        {
            Console.WriteLine($"Processing {id} with {Thread.CurrentThread.ManagedThreadId}");
            Task.Delay(1000);
            counter++;
            Console.WriteLine($"Processed {id} with {Thread.CurrentThread.ManagedThreadId}");
        }

        #endregion

        #region Day 6
        public static void HighAllocationLoop()
        {
            for(int i = 0;i < 1_000_000; i++)
            {
                var data = new byte[1000];
            }
        }

        public static async Task MemoryPressure()
        {
            var buffer = new byte[200_000];
            await Task.Delay(2000);
        }

        public static async Task RunPressure()
        {
            var tasks = new List<Task>();

            for (int i = 0; i < 1000; i++)
            {
                tasks.Add(MemoryPressure());
            }

            await Task.WhenAll(tasks);
        }

        #endregion
    }

}

