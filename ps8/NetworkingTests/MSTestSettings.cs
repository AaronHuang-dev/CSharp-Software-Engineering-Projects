// <copyright file="MSTestSettings.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

// Run these tests one at a time. They block on real sockets with time limits, and
// running many at once mainly makes them compete for threads and time out on a busy machine.
[assembly: DoNotParallelize]
