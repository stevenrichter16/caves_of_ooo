// Optional development check. The art study itself runs offline without Playwright.
const { chromium } = require("playwright");
const { pathToFileURL } = require("node:url");
const path = require("node:path");
const assert = require("node:assert/strict");
(async () => {
  const browser = await chromium.launch({ channel: "chrome", headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 1440, height: 1040 }, reducedMotion: "reduce" });
    const errors = [];
    page.on("pageerror", (error) => errors.push(error.message));
    page.on("requestfailed", (request) => errors.push(request.url()));
    await page.goto(pathToFileURL(path.join(__dirname, "index.html")).href);
    const canvas = page.locator("#bank");
    const status = () => page.locator("#status").innerText();
    const click = async (i, j) => {
      const bb = await canvas.boundingBox();
      await page.mouse.click(bb.x + (bb.width * (i + 0.5)) / 25, bb.y + (bb.height * (j + 0.5)) / 11);
    };
    const key = (k) => page.keyboard.press(k);
    const expect = async (re) => {
      await page.waitForFunction(
        (source) => new RegExp(source, "i").test(document.getElementById("status").textContent),
        re,
        { timeout: 4900 },
      );
      console.log(await status());
    };
    await page.locator("#motion").click();
    await click(22, 5);
    await expect("End of the timber pier");
    await key("ArrowRight");
    await expect("water below");
    await key("3");
    await page.waitForTimeout(210);

    await key("ArrowLeft");
    await expect("Timber pier");
    await key("r");
    await click(4, 4);
    await expect("close the workshop door");
    await key("c");
    await expect("door closes");
    await key("ArrowUp");
    await expect("press c");
    await key("c");
    await expect("door opens");
    await key("ArrowUp");
    await key("ArrowUp");
    await expect("inside the peat");
    await key("1");
    await key("ArrowDown");
    await key("ArrowDown");
    await expect("close the workshop door");
    await key("2");
    await key("ArrowLeft");
    await key("ArrowLeft");
    await expect("open the chest");
    await key("c");
    await expect("dark chest opens");
    await key("3");
    await key("c");
    await expect("dark chest closes");
    await click(6, 3);
    await expect("light chest opens");
    await click(9, 3);
    await expect("peat cakes");
    await key("2");
    await click(11, 1);
    await expect("beneath");
    await page.locator("#plate").click();
    for (const k of ["1", "2", "3"]) {
      await key(k);
      await page.locator("#scene").evaluate((img) => img.decode());
      assert.deepEqual(
        await page.locator("#scene").evaluate((img) => [img.naturalWidth, img.naturalHeight]),
        [1536, 1024],
      );
    }
    await page.locator("#play").click();
    await page.locator("#grid").click();
    await expect("Pale cells");
    await page.locator("#motion").click();
    await key("r");
    const a = await canvas.screenshot();
    await page.waitForTimeout(500);
    assert.ok(a.equals(await canvas.screenshot()));
    console.log("paused");
    await page.locator("#motion").click();
    await page.waitForTimeout(370);
    assert.ok(!a.equals(await canvas.screenshot()));
    console.log("animated");
    await page.setViewportSize({ width: 390, height: 844 });
    await key("g");
    assert.equal(await page.evaluate(() => document.documentElement.scrollWidth), 390);
    assert.deepEqual(errors, []);
    console.log("Peat bank art study passed.");
  } finally {
    await browser.close();
  }
})().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
