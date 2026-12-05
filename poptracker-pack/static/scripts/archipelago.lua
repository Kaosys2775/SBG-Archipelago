-- Archipelago handlers for the Super Battle Golf tracker.
-- Tables used here (ALL_CODES, ITEM_TARGETS, LOCATION_TARGETS, POWER_ITEM_NAME, MAX_BONUS_TIERS) come from tables.lua.

local currentItemIndex = -1
local powerSteps = 0
local startingPowerCap = 25
local powerCapIncrement = 25
local speedSteps = 0
local windSteps = 0
local speedIncrement = 50
local maxSpeed = 300
local speedMode = 0   -- 0 progressive, 1 locked, 2 free
local windMode = 0
local restrictPower = true
local bonusTierLimit = 0
local speedrunChecks = false
local chipInChecks = false
local holePars = {}
-- [hole code] = { [slot] = true }; slot 0 is the base "complete the hole" check, 1.. are the bonus tiers.
local checkedSlots = {}

local function findItem(code)
  return Tracker:FindObjectForCode(code)
end

local function setActive(code, active)
  local object = findItem(code)
  if object then
    object.Active = active
  end
end

local function updatePowerCap()
  local object = findItem("power_cap")
  if not object then
    return
  end
  local cap = restrictPower and math.min(100, startingPowerCap + powerSteps * powerCapIncrement) or 100
  object.Active = true
  object:SetOverlay(restrictPower and (tostring(cap) .. "%") or "FREE")
end

-- The highest player speed and wind setting allowed so far. Wind is always at least Low; each Progressive Wind item
-- adds the next setting in this order.
local WIND_STEP_NAMES = { "Off", "Mod", "High", "Esc" }

local function updateSpeedAndWind()
  local speed = findItem("player_speed")
  if speed then
    speed.Active = true
    if speedMode == 2 then
      speed:SetOverlay("FREE")
    elseif speedMode == 1 then
      speed:SetOverlay("100%")
    else
      speed:SetOverlay(tostring(math.min(maxSpeed, 100 + speedSteps * speedIncrement)) .. "%")
    end
  end
  local wind = findItem("wind")
  if wind then
    wind.Active = true
    if windMode == 2 then
      wind:SetOverlay("FREE")
    elseif windMode == 1 or windSteps == 0 then
      wind:SetOverlay("Low")
    else
      wind:SetOverlay(WIND_STEP_NAMES[math.min(windSteps, #WIND_STEP_NAMES)])
    end
  end
end

-- How many checks a hole has in this seed: the base check plus every bonus tier the hole can have.
local function totalChecks(holeIndex)
  local styleChecks = (speedrunChecks and 1 or 0) + (chipInChecks and 1 or 0)
  local par = holePars[holeIndex + 1]
  if not par then
    return 1 + styleChecks
  end
  -- A tier that needs a hole in one is left out, so a hole has tiers up to one under par.
  local tiersForPar = math.min(math.max(par - 1, 0), MAX_BONUS_TIERS)
  return 1 + math.min(bonusTierLimit, tiersForPar) + styleChecks
end

local function refreshHoleOverlay(code)
  local object = findItem(code)
  if not object then
    return
  end
  local holeIndex = tonumber(string.match(code, "^hole_(%d+)$"))
  if not holeIndex then
    return
  end
  local done = 0
  for _ in pairs(checkedSlots[code] or {}) do
    done = done + 1
  end
  local total = totalChecks(holeIndex)
  if done == 0 then
    object:SetOverlay("")
  else
    object:SetOverlay(done .. "/" .. total)
  end
  if done > 0 and done >= total then
    object:SetOverlayColor("#7CFC00")
  else
    object:SetOverlayColor("")
  end
end

-- [hole code] = true for every hole unlocked so far, and how many of each course that is.
local unlockedHoles = {}
local unlockedPerCourse = {}

-- A course tile shows "unlocked/total" until every hole is unlocked, then it is a plain, filled-in tile.
local function refreshCourseTile(courseCode)
  local object = findItem(courseCode)
  if not object then
    return
  end
  local unlocked = unlockedPerCourse[courseCode] or 0
  local total = COURSE_HOLE_COUNT[courseCode] or 0
  -- The tile stays grey until the whole course is unlocked; the count says how far along it is.
  object.Active = total > 0 and unlocked >= total
  if unlocked >= total then
    object:SetOverlay("")
  else
    object:SetOverlay(unlocked .. "/" .. total)
  end
end

local function noteHoleUnlocked(holeCode)
  local courseCode = HOLE_COURSE[holeCode]
  if not courseCode or unlockedHoles[holeCode] then
    return
  end
  unlockedHoles[holeCode] = true
  unlockedPerCourse[courseCode] = (unlockedPerCourse[courseCode] or 0) + 1
  refreshCourseTile(courseCode)
end

-- The win conditions. Each has a tile; the ones the seed chose show "progress/target", the others "off". The mod publishes
-- the progress as "name=value/target:met;name=value/target:met" under the key named in the slot data.
local goalProgressKey = nil
local selectedGoals = {}

local function showGoal(name, value, target, met)
  local object = findItem(GOAL_CODES[name])
  if not object then
    return
  end
  object.Active = met
  object:SetOverlay(value .. "/" .. target)
  object:SetOverlayColor(met and "#7CFC00" or "")
end

local function holesInSeed(slotData)
  local included = {}
  for _, course in ipairs(slotData["included_courses"] or {}) do
    included[course] = true
  end
  local count = 0
  for _, course in ipairs(slotData["course_of_hole"] or {}) do
    if included[course] then
      count = count + 1
    end
  end
  return count
end

-- What each chosen goal needs, so the tiles read "0/81" before the first hole is finished.
local function setUpGoalTiles(slotData)
  selectedGoals = {}
  local holes = holesInSeed(slotData)
  local count = math.min(slotData["goal_hole_count"] or holes, holes)
  for _, id in ipairs(slotData["goals"] or { 0 }) do
    local name = GOAL_NAMES_BY_ID[id]
    if name then
      selectedGoals[name] = (name == "all_holes") and holes or (name == "total_under_par" and (slotData["goal_under_par"] or 0) or count)
    end
  end
  for name in pairs(GOAL_CODES) do
    local object = findItem(GOAL_CODES[name])
    if object then
      if selectedGoals[name] then
        showGoal(name, 0, selectedGoals[name], false)
      else
        object:SetOverlay("off")
      end
    end
  end
end

local function onGoalProgress(key, value)
  if key ~= goalProgressKey or type(value) ~= "string" then
    return
  end
  for entry in string.gmatch(value, "[^;]+") do
    local name, done, target, met = string.match(entry, "^([%w_]+)=(-?%d+)/(-?%d+):([01])$")
    if name and GOAL_CODES[name] and selectedGoals[name] then
      showGoal(name, tonumber(done), tonumber(target), met == "1")
    end
  end
end

-- Called when connecting to a (new) server: forget everything and start from what the seed says.
function onClear(slotData)
  slotData = slotData or {}
  currentItemIndex = -1
  powerSteps = 0
  speedSteps = 0
  windSteps = 0
  checkedSlots = {}
  unlockedHoles = {}
  unlockedPerCourse = {}
  startingPowerCap = slotData["starting_power_cap"] or 25
  powerCapIncrement = slotData["power_cap_increment"] or 25
  restrictPower = slotData["restrict_power"] ~= false
  speedMode = slotData["player_speed_mode"] or 0
  windMode = slotData["wind_mode"] or 0
  speedIncrement = slotData["player_speed_increment"] or 50
  maxSpeed = slotData["max_player_speed"] or 300
  bonusTierLimit = slotData["bonus_checks"] or 0
  speedrunChecks = slotData["speedrun_checks"] == true
  chipInChecks = slotData["chip_in_checks"] == true
  holePars = slotData["hole_pars"] or {}

  for _, code in ipairs(ALL_CODES) do
    local object = findItem(code)
    if object then
      object.Active = false
      object:SetOverlay("")
      -- Everything is tracked automatically, so a stray click must not change it.
      pcall(function() object.IgnoreUserInput = true end)
    end
  end
  updatePowerCap()
  updateSpeedAndWind()
  for courseCode in pairs(COURSE_HOLE_COUNT) do
    refreshCourseTile(courseCode)
  end

  -- Diving and jumping that the seed leaves unlocked have no item to receive, so their tiles are lit from the start.
  if slotData["dive_unlock"] == 0 then
    setActive("dive", true)
  end
  if slotData["jump_unlock"] == 0 then
    setActive("jump", true)
  end
  -- Settings the seed does not restrict have no items, so their tiles are lit from the start.
  if slotData["restrict_angles"] == false then
    for _, code in ipairs(ALL_CODES) do
      if string.match(code, "^angle_") or code == "free_aim" then
        setActive(code, true)
      end
    end
  end
  if slotData["restrict_holes"] == false then
    for _, code in ipairs(ALL_CODES) do
      if HOLE_COURSE[code] then
        setActive(code, true)
        noteHoleUnlocked(code)
      end
    end
  end

  setUpGoalTiles(slotData)
  goalProgressKey = slotData["goal_progress_key"]
  if goalProgressKey then
    Archipelago:SetNotify({ goalProgressKey })
    Archipelago:Get({ goalProgressKey })
  end
end

-- Called for every item received, including all the earlier ones again after a reconnect.
function onItem(index, itemId, itemName, playerNumber)
  if index <= currentItemIndex then
    return
  end
  currentItemIndex = index

  if itemName == POWER_ITEM_NAME then
    powerSteps = powerSteps + 1
    updatePowerCap()
    return
  end
  if itemName == SPEED_ITEM_NAME then
    speedSteps = speedSteps + 1
    updateSpeedAndWind()
    return
  end
  if itemName == WIND_ITEM_NAME then
    windSteps = windSteps + 1
    updateSpeedAndWind()
    return
  end

  local codes = ITEM_TARGETS[itemName]
  if not codes then
    return
  end
  for _, code in ipairs(codes) do
    if HOLE_COURSE[code] then
      setActive(code, true)
      noteHoleUnlocked(code)
    elseif not COURSE_HOLE_COUNT[code] then
      setActive(code, true)
    end
  end
end

-- Called for every location that is checked, including the earlier ones again after a reconnect.
function onLocation(locationId, locationName)
  local target = LOCATION_TARGETS[locationId]
  if not target then
    return
  end
  local code, slot = target[1], target[2]
  if code == "driving_range" then
    setActive(code, true)
    return
  end
  checkedSlots[code] = checkedSlots[code] or {}
  checkedSlots[code][slot] = true
  refreshHoleOverlay(code)
end

Archipelago:AddClearHandler("sbg clear", onClear)
Archipelago:AddItemHandler("sbg item", onItem)
Archipelago:AddLocationHandler("sbg location", onLocation)
-- The goal progress arrives once when asked for (Get) and again whenever the mod updates it (SetNotify).
Archipelago:AddRetrievedHandler("sbg goal get", onGoalProgress)
Archipelago:AddSetReplyHandler("sbg goal set", function(key, value) onGoalProgress(key, value) end)
