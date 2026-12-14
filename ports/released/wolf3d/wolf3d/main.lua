-------------------------------------------------------------------------------------------
-- INITIALIZATION -------------------------------------------------------------------------
-------------------------------------------------------------------------------------------

-- Splash globals
local splashlib = require("launcher/splash")
local splash
local fadeParams = {
    fadeAlpha = 1,
    fadeDurationFrames = 20,
    fadeTimer = 0,
    fadeType = "in", -- can be "in" or "out"
    fadeFinished = false
}

-- Menu globals
local bg
local menus = {
    mainMenu = {},
    subfolders = {},
    filePaths = {}
}
local selectedMenu = "mainMenu"
local fileMappings = {}
local menuPositionYPercentage = 0.6   -- 60% vertical
local menuPositionXPercentage = 0.98   -- 98% horizontal
local maxVisibleItems = 5  -- Number of items to display at once
local startIndex = 0       -- Index of the first item in the visible range
local selectedOption = 1
local currentPath = "wolffiles"  -- Start in the main wolffiles folder
local previousPath = ""

-- Font globals
local referenceWidth = 1050
local referenceHeight = 900
local normalColor = {0.5, 0.5, 0.5, 1}  -- Gray for non-selected
local selectedColor = {1, 1, 1, 1}      -- White for selected
local currentColors = {}
local transitionSpeed = 2
local font

-- Load radio selection from file
function readFromFile(filename)
    local fileHandle = io.open(filename, "r")
    if fileHandle then
        local content = fileHandle:read("*all"):match("^%s*(.-)%s*$")
        fileHandle:close()
        return content
    else
        print("Error opening " .. filename .. " for reading")
        return nil
    end
end

-- Radio button globals
local radioButtonBaseSize = 25           -- Base size of the radio button
local radioButtonBaseSpacing = 175       -- Base spacing between the radio buttons
local radioButtonBaseLabelOffset = 20    -- Base space between radio button and label text
local radioButtonYPercentage = 0.90      -- Radio button Y position (range 0.00 - 1.00)
local radioButtonXPercentage = 0.60      -- Radio button X position (range 0.00 - 1.00)
local fontSizeScaleFactor = 1.0          -- Scale factor for font size relative to button size
local radioFile = "launcher/radio.txt"
local radioContent = readFromFile(radioFile)
local selectedRadioOption = (radioContent == "1" and 1) or (radioContent == "2" and 2) or 1

-- Input globals
local inputCooldown = 0.2
local timeSinceLastInput = 0
local escapePressed = false
local gamepadAPressed = false

function setupWindow()
    love.window.setTitle("Minilauncher")
    love.window.setFullscreen(true, "desktop")
    love.window.setMode(0, 0)
end

-- Draw order
function love.draw()
    if splash and not splash.done then
        splash:draw()
    else
        drawBackground()
		drawMenu()
        drawRadioButtons()
        fadeScreen(fadeParams.fadeType)
    end
end

function loadMusic()
    if backgroundMusic and backgroundMusic:isPlaying() then
        love.audio.stop(backgroundMusic)
    end

    backgroundMusic = love.audio.newSource("launcher/assets/audio/music/menu.ogg", "stream")

    if backgroundMusic then
        backgroundMusic:setLooping(true)
        love.audio.play(backgroundMusic)
    end
end

function fadeOutBackgroundMusic()
    local fadeDuration = 0.5  -- Fade duration in seconds

    if backgroundMusic and backgroundMusic:isPlaying() then
        local initialVolume = backgroundMusic:getVolume()

        local startTime = love.timer.getTime()
        local elapsedTime = 0

        while elapsedTime < fadeDuration do
            elapsedTime = love.timer.getTime() - startTime
            local progress = elapsedTime / fadeDuration
            local currentVolume = initialVolume * (1 - progress)

            backgroundMusic:setVolume(currentVolume)
            love.timer.sleep(0.01)  -- Adjust sleep time for smoother effect
        end

        love.audio.stop(backgroundMusic)
    end
end
	
function playUISound(actionType)
    local soundMapping = {
        toggle = "launcher/assets/audio/fx/toggle.ogg",
        enter = "launcher/assets/audio/fx/enter.ogg"
    }

    local soundPath = soundMapping[actionType]

    if soundPath then
        love.audio.play(love.audio.newSource(soundPath, "static"))
    end
end

function fadeScreen(fadeDirection)
    fadeParams.fadeTimer = fadeParams.fadeTimer + 1
    local progress = fadeParams.fadeTimer / fadeParams.fadeDurationFrames

    if fadeDirection == "in" then
        fadeParams.fadeAlpha = 1 - progress
    elseif fadeDirection == "out" then
        fadeParams.fadeAlpha = progress
    end

    if fadeParams.fadeTimer >= fadeParams.fadeDurationFrames then
        fadeParams.fadeAlpha = fadeDirection == "in" and 0 or 1
        fadeParams.fadeFinished = true
    end

    love.graphics.setColor(0, 0, 0, fadeParams.fadeAlpha)
    love.graphics.rectangle("fill", 0, 0, love.graphics.getWidth(), love.graphics.getHeight())

    -- Check for quit combinations
    if love.keyboard.isDown("z") and love.keyboard.isDown("x") then
        love.event.quit()
    end

    local gamepad = love.joystick.getJoysticks()[1]
    if gamepad and gamepad:isGamepadDown("rightshoulder") and gamepad:isGamepadDown("leftshoulder") then
        love.event.quit()
    end

    love.graphics.setColor(1, 1, 1, 1)
end

function loadBackground()
    if bg then
        bg:release()
    end

    bg = love.graphics.newImage("launcher/assets/wolfbg.png")
end

function drawBackground()
    if not bg then
        return
    end

    local windowWidth, windowHeight = love.graphics.getDimensions()

    love.graphics.draw(bg, 0, 0, 0, windowWidth / bg:getWidth(), windowHeight / bg:getHeight())
end

-- Setup regular font based on window size
function setupFonts()
    local displayWidth, displayHeight = love.graphics.getDimensions()

    local scaleFactor = math.min(displayWidth / referenceWidth, displayHeight / referenceHeight)

    local fontSize = 44 * scaleFactor

    font = love.graphics.newFont("launcher/assets/font/Proxima Nova Regular Italic.otf", fontSize)
    font:setFilter("linear", "linear")

    love.graphics.setFont(font)
end

function initializeColors()
    for i = 1, #menus[selectedMenu] do
        currentColors[i] = {unpack(normalColor)}
    end
end

-- Init -- splash screen
function love.load()
    setupWindow()
    setupFonts()
    loadMenuOptions()
    loadBackground()
    initializeColors()
    loadMusic()

    local width, height = love.graphics.getDimensions()
    initializeSplashScreen(width, height)

    fadeParams.fadeAlpha = 1
    fadeParams.fadeDurationFrames = 20
    fadeParams.fadeTimer = 0
    fadeParams.fadeType = "in"
    fadeParams.fadeFinished = false
end

function initializeSplashScreen(width, height)
    local splashConfig = {
        background = {0, 0, 0},
    }

    splash = splashlib(splashConfig, width, height)
end

function love.gamepadpressed(joystick, button)
    if splash and button == "b" then
        splash:skip()
    end
end

function to_lower(str)
    return str:lower()
end

function resetMenu()
    menus.mainMenu = {}
    menus.subfolders = {}
    menus.filePaths = {}
    selectedMenu = "mainMenu"
    startIndex = 0
    selectedOption = 1
end

-------------------------------------------------------------------------------------------
-- DYNAMIC MENU BUIULDING -----------------------------------------------------------------
-------------------------------------------------------------------------------------------
function readWolfFile(filePath)
    if not love.filesystem.getInfo(filePath) then
        print("[LOG]: .wolf file not found at", filePath)
        return nil
    end

    local contents, size = love.filesystem.read(filePath)
    if not contents then
        print("[LOG]: Failed to read .wolf file at", filePath)
        return nil
    end

    local dataPaths = {}
    local modPaths = {}

    for line in contents:gmatch("[^\r\n]+") do
        -- Stop processing if the EOF marker is found
        if line:match("^%s*--%s*end%s*--%s*$") then
            break
        end

        -- Remove leading/trailing whitespace from the line
        line = line:match("^%s*(.-)%s*$")

        local key, value = line:match("^(%S+)%s*=%s*(.+)$")
        if key and value then
            if key == "DATA" then
                table.insert(dataPaths, value:lower())
            elseif key == "MOD" then
                table.insert(modPaths, value:lower())
            end
        else
            print("[LOG]: Skipping malformed line in .wolf file:", line)
        end
    end

    return {data = dataPaths, mods = modPaths}
end

function loadMenuOptions()
    resetMenu()

    menus.subfolders = {}
    menus.filePaths = {}

    local items = love.filesystem.getDirectoryItems(currentPath)

    for _, item in ipairs(items) do
        local fullPath = currentPath .. "/" .. item
        local info = love.filesystem.getInfo(fullPath)

        if info then
            if info.type == "directory" then
                table.insert(menus.subfolders, item)
            elseif info.type == "file" and item:match("%.wolf$") then
                local fileName = item:match("(.+)%.wolf$")
                if fileName then
                    local wolfFileData = readWolfFile(fullPath)
                    if wolfFileData then
                        local allValid = true
                        local dataDir = "data"

                        -- Validate DATA extensions
                        for _, ext in ipairs(wolfFileData.data) do
                            local matched = false
                            for _, file in ipairs(love.filesystem.getDirectoryItems(dataDir)) do
                                if file:lower():match("%." .. ext:lower() .. "$") then
                                    matched = true
                                    break
                                end
                            end
                            if not matched then
                                print("[LOG]: Missing data file with extension: ." .. ext)
                                allValid = false
                                break
                            end
                        end
                        
                        -- Validate MOD files
                        for _, mod in ipairs(wolfFileData.mods) do
                            if not validateFiles({mod}) then allValid = false break end
                        end
                        if allValid then
                            table.insert(menus.filePaths, fileName)
                        else
                            print("[LOG]: Skipping invalid .wolf file:", fileName)
                        end
                    end
                end
            end
        end
    end

    -- Add folders to menu
    table.sort(menus.subfolders)
    for _, folder in ipairs(menus.subfolders) do
        table.insert(menus.mainMenu, "[Folder] " .. folder .. "/")
    end

    -- Add .wolf files to menu
    table.sort(menus.filePaths)
    for _, fileName in ipairs(menus.filePaths) do
        table.insert(menus.mainMenu, fileName)
    end

    table.insert(menus.mainMenu, "Exit")
end

function scanBaseDirectory(subdir, results)
    results = results or {}
    local base = subdir or "wolffiles"

    for _, item in ipairs(love.filesystem.getDirectoryItems(base)) do
        local fullPath = base .. "/" .. item
        local info = love.filesystem.getInfo(fullPath)

        if info then
            if info.type == "directory" then
                scanBaseDirectory(fullPath, results)
            elseif fullPath:match("%.wolf$") then
                table.insert(results, fullPath)
            end
        end
    end

    return results
end

function validateFiles(filePaths)
    for _, relativePath in ipairs(filePaths) do
        if not love.filesystem.getInfo(relativePath) then
            print("[LOG]: File not found:", relativePath)
            return false
        end
    end
    return true
end

-------------------------------------------------------------------------------------------
-- INPUT HANDLING -------------------------------------------------------------------------
-------------------------------------------------------------------------------------------
function handleInput()
    local gamepad = love.joystick.getJoysticks()[1]
    handleDefaultMenuInput(gamepad)
end

local pathStack = {}

function handleSubMenu(button)
    if button == "A" then
        local selectedItem = menus.mainMenu[selectedOption]
        if selectedItem:match("^%[Folder%]") then
            local subfolderName = selectedItem:match("%[Folder%] (.+)$")
            if subfolderName then
                table.insert(pathStack, currentPath)
                currentPath = currentPath .. "/" .. subfolderName
                loadMenuOptions()
                drawMenu()
                timeSinceLastInput = 0
            end
        end
    elseif button == "B" then
        if currentPath ~= "wolffiles" then
            currentPath = table.remove(pathStack) or currentPath  -- Ensure pathStack is not empty
            loadMenuOptions()
            drawMenu()
            timeSinceLastInput = 0
        end
    end
end

function handleDefaultMenuInput(gamepad)
    if love.keyboard.isDown("up") or (gamepad and gamepad:isGamepadDown("dpup")) then
        selectPreviousOption()
        playUISound("toggle")
    elseif love.keyboard.isDown("down") or (gamepad and gamepad:isGamepadDown("dpdown")) then
        selectNextOption()
        playUISound("toggle")
    elseif (gamepad and gamepad:isGamepadDown("leftshoulder")) then
        selectedRadioOption = 1  -- "EC Wolf" selected
        selectRadioOption()
        playUISound("toggle")
    elseif (gamepad and gamepad:isGamepadDown("rightshoulder")) then
        selectedRadioOption = 2  -- "LZ Wolf" selected
        selectRadioOption()
        playUISound("toggle")
    elseif love.keyboard.isDown("return") or (gamepad and gamepad:isGamepadDown("a")) then
        local selectedItem = menus.mainMenu[selectedOption]
        if selectedItem:match("^%[Folder%]") then
            handleSubMenu("A")
        else
            handleSelection()
        end
        playUISound("enter")
    elseif (gamepad and gamepad:isGamepadDown("b")) then
        handleSubMenu("B")
        playUISound("back")
    end
end


function selectPreviousOption()
    selectedOption = selectedOption - 1
    if selectedOption < 1 then
        selectedOption = #menus[selectedMenu]
    end
    timeSinceLastInput = 0
end

function selectNextOption()
    selectedOption = selectedOption + 1
    if selectedOption > #menus[selectedMenu] then
        selectedOption = 1
    end
    timeSinceLastInput = 0
end

function selectRadioOption()
    timeSinceLastInput = 0
end

--------------------------------------------------------------------------------------
-- DRAW MENU -------------------------------------------------------------------------
--------------------------------------------------------------------------------------
function drawMenu()
    love.graphics.setColor(1, 1, 1, 1)

    local windowHeight = love.graphics.getHeight()
    local windowWidth = love.graphics.getWidth()
    local optionYStart = windowHeight * menuPositionYPercentage
    local optionX = windowWidth * menuPositionXPercentage
    local optionSpacing = font:getHeight() * 1.5

    if #menus[selectedMenu] == 0 then
        return
    end

    -- Calculate the starting Y position so that the menu is centered vertically
    local totalMenuHeight = math.min(maxVisibleItems, #menus[selectedMenu]) * optionSpacing
    local optionY = optionYStart - (totalMenuHeight / 2)
    
    -- Draw the header (currentPath)
    local headerStatic = "Path: "
    local headerStaticWidth = font:getWidth(headerStatic)
    local headerStaticX = ((windowWidth - headerStaticWidth) / 2) + (windowWidth * 0.05)

    local truncatedPath = currentPath
    local headerLabelWidth = font:getWidth(truncatedPath)
    local headerLabelX = (windowWidth - headerLabelWidth) - 50

    -- Check if the headerLabelX overlaps headerStaticX
    while headerLabelX < (headerStaticX + headerStaticWidth + (windowWidth * 0.01)) do
        local firstSlashIndex = truncatedPath:find("/")
        if not firstSlashIndex then
            -- If no "/" is found, break to prevent infinite loop
            truncatedPath = "..."
            break
        end
    
        truncatedPath = truncatedPath:sub(firstSlashIndex + 1)
    
        headerLabelWidth = font:getWidth(truncatedPath)
    
        headerLabelX = (windowWidth - headerLabelWidth) - 50
    
        if headerLabelX >= (headerStaticX + headerStaticWidth) then
            truncatedPath = ".../" .. truncatedPath
            break
        end
    end

    local headerY = (windowHeight * menuPositionYPercentage / 2)
    love.graphics.setFont(font)
    love.graphics.setColor(0.5, 1, 1, 1)
    love.graphics.print(headerStatic, headerStaticX, headerY)
    love.graphics.print(truncatedPath, headerLabelX, headerY)
    love.graphics.setColor(1, 1, 1, 1)

    -- Draw the options
    for i = 0, math.min(maxVisibleItems - 1, #menus[selectedMenu] - 1) do
        local index = (selectedOption + i - 1) % #menus[selectedMenu] + 1  -- Wrap around the menu options

        local option = menus[selectedMenu][index]
        love.graphics.setFont(font)

        if font and type(option) == "string" then
            if index == selectedOption then
                love.graphics.setColor(1, 1, 1, 1)
            else
                -- If the option is a folder, use a dull yellow when not selected
                if option:match("^%[Folder%]") then
                    love.graphics.setColor(0.8, 0.8, 0, 1)
                else
                    love.graphics.setColor(currentColors[index] or {1, 1, 1, 1})
                end
            end

            local textWidth = font:getWidth(option)
            love.graphics.print(option, optionX - textWidth, optionY + i * optionSpacing)
        end
    end

    love.graphics.setColor(1, 1, 1, 1)
end

function drawRadioButtons()
    love.graphics.setColor(1, 1, 1, 1)
    local windowWidth, windowHeight = love.graphics.getDimensions()

    local scaleFactor = math.min(windowWidth / referenceWidth, windowHeight / referenceHeight)

    local radioButtonSize = radioButtonBaseSize * scaleFactor
    local radioButtonSpacing = radioButtonBaseSpacing * scaleFactor
    local radioButtonLabelOffset = radioButtonBaseLabelOffset * scaleFactor

    local fontSize = radioButtonSize * 0.8
    love.graphics.setFont(love.graphics.newFont(fontSize))

    local radioX = windowWidth * radioButtonXPercentage
    local radioY = windowHeight * radioButtonYPercentage

    for i, label in ipairs({"EC Wolf", "LZ Wolf"}) do
        local buttonX = radioX + (i - 1) * (radioButtonSize + radioButtonSpacing)

        love.graphics.circle("line", buttonX, radioY, radioButtonSize / 2)

        if selectedRadioOption == i then
            love.graphics.circle("fill", buttonX, radioY, radioButtonSize / 4)
        end

        love.graphics.print(label, buttonX + radioButtonLabelOffset, radioY - fontSize / 2)
    end

    local helpText = "Use L/R to select an engine"
    local helpTextWidth = love.graphics.getFont():getWidth(helpText)
    local buttonsWidth = #({"EC Wolf", "LZ Wolf"}) * (radioButtonSize + radioButtonSpacing) - radioButtonSpacing
    local buttonsCenterX = radioX + buttonsWidth / 2
    local helpTextX = buttonsCenterX - helpTextWidth / 2 + (windowWidth * 0.02)
    love.graphics.print(helpText, helpTextX, radioY + fontSize)
end

-----------------------------------------------------------------------------------
-- HANDLE SELECTION ---------------------------------------------------------------
-----------------------------------------------------------------------------------
function handleSelection()
    local selectedGame = menus[selectedMenu][selectedOption]
    local radioOptions = { "ecwolf", "lzwolf" }
    local selectedGameFile = "selected_game.txt"
    local radioFile = "launcher/radio.txt"

    local gameEngineName = radioOptions[selectedRadioOption]
    if not gameEngineName then
        print("Error: Invalid selectedRadioOption.")
        return
    end

    local fullGamePath
    if selectedGame == "Exit" then
        fullGamePath = selectedGame
    else
        fullGamePath = currentPath .. "/" .. selectedGame .. ".wolf"
    end

    local function writeToFile(filename, content)
        local file = io.open(filename, "w")
        if file then
            file:write(content)
            file:close()
        else
            print("Error: Cannot write to " .. filename)
        end
    end

    writeToFile(selectedGameFile, fullGamePath .. "\n" .. gameEngineName .. "\n")
    writeToFile(radioFile, tostring(selectedRadioOption) .. "\n")

    fadeOutBackgroundMusic()
    fadeParams.fadeTimer = 0
    fadeParams.fadeType = "out"
    fadeParams.fadeFinished = false

    -- Update function to handle quitting after fade-out
    function love.update(dt)
        if fadeParams.fadeFinished then
            love.event.quit()
        end
    end
end

-------------------------------------------------------------------------------------------
-- UPDATE LOGIC ---------------------------------------------------------------------------
-------------------------------------------------------------------------------------------
function love.update(dt)
	timeSinceLastInput = timeSinceLastInput + dt

    if splash and not splash.done then
        splash:update(dt)
        return
    end

    -- Transition from splash screen to main content
    if splash and splash.done and not splash.skipped then
        splash = nil
        fadeParams.fadeTimer = 0
        fadeParams.fadeFinished = false
        fadeParams.fadeType = "in"
    end

		if timeSinceLastInput >= inputCooldown then
            if isNumberPadActive then
                handleNumberPadInput()
            else
                handleInput()
            end
		end
end