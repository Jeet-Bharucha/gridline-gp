# Gridline GP workshop

Finish a Quick Race or a Championship round to earn 250 credits per lap plus a finish bonus of 600, 350, 200 or 100 credits for first, second, third or the rest of the field. A win earns two blueprints. Other finishes earn one. New garages start with 1,600 credits and two blueprints.

Open Workshop and select a design to preview it. Buy equips the item. Select Team colours to return to your custom paint, or edit a colour in Garage. Racewear changes the driver's helmet, sleeves, gloves and shoulders.

Each chassis has its own three levels of engine, floor and brake upgrades. Level n costs 500 × n credits and n blueprints. Time Trial and Online use standard chassis performance with the player's normal setup. Rewards and inventory live in local browser storage, shared by users of that browser profile. Clearing site data erases them. No real-money checkout, cloud inventory or fraud protection is included.

## Track data and compatibility

The ten layouts use projected and rescaled centre lines from [Tomislav Bacinger's circuit dataset](https://github.com/bacinger/f1-circuits) under the [MIT license](CIRCUITS-LICENSE.md). Source IDs in calendar order are it-1922, mc-1929, gb-1948, jp-1962, be-1925, br-1940, us-2012, au-1953, sg-2008 and bh-2002. The bridge at Suzuka is an approximate height profile. Scenery, grip, aero, tyre behaviour and cars are artistic or simplified simulations. No official affiliation.

New times use the -v2 suffix in lap_times and local bests. Existing records stay intact. Realtime uses separate v2 rooms, so everyone in a race needs this build. No database migration required for the included schema.

## Checks

Run node --test tests/career.test.cjs for the economy checks. To smoke test manually, preview a locked chassis and return to the menu, buy a suit, refresh and inspect Garage. Check that a quick race pays only once, a Time Trial ghost follows the new route, and two signed-in players can join a room and see each other's cosmetics.
