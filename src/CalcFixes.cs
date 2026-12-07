using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DSPCalculator;
using DSPCalculator.Compatibility;
using DSPCalculator.Logic;
using DSPCalculator.UI;
using UnityEngine;
using UnityEngine.UI;

public static class CalcFixes
{
	// The settings checkboxes on the Main Info page sit in two columns at fixed spots (relics at x 0, the rest at x 110,
	// the percentage inputs at x 215). Their labels kept the width of the game's checkbox they were cloned from, so
	// "Proliferator Extra" ran under its input and "Round up ..." wrapped onto the line below. Each label now ends where
	// the next thing starts and shrinks its font until it fits.
	public static void FitCheckBoxLabels(UICalcWindow w)
	{
		if (w == null || w.txtRoundUp == null)
		{
			return;
		}
		Transform group = w.txtRoundUp.transform.parent.parent;
		RectTransform panel = group.parent != null ? group.parent.parent as RectTransform : null;
		float panelRight = (panel != null) ? group.InverseTransformPoint(panel.TransformPoint(new Vector3(panel.rect.xMax, 0f, 0f))).x : 250f;
		FitLabel(w.txtBluebuff, group, 106f);
		FitLabel(w.txtEnergyBurst, group, 106f);
		FitLabel(w.txtDirac, group, 106f);
		FitLabel(w.txtInferior, group, 106f);
		FitLabel(w.txtIncMilli, group, 212f);
		FitLabel(w.txtAccMilli, group, 212f);
		FitLabel(w.txtRoundUp, group, panelRight - 6f);
		FitLabel(w.txtSolveProlifer, group, panelRight - 6f);
		FitLabel(w.txtMixbelt, group, panelRight - 6f);
	}

	// right: where the label must end, in the checkbox group's space. Its left edge stays where it is.
	private static void FitLabel(Text text, Transform group, float right)
	{
		if (text == null)
		{
			return;
		}
		RectTransform rt = text.rectTransform;
		RectTransform box = rt.parent as RectTransform;
		if (box == null)
		{
			return;
		}
		float left = group.InverseTransformPoint(rt.TransformPoint(new Vector3(rt.rect.xMin, 0f, 0f))).x;
		float inset = box.InverseTransformPoint(rt.TransformPoint(new Vector3(rt.rect.xMin, 0f, 0f))).x - box.rect.xMin;
		float width = right - left;
		if (width < 20f)
		{
			return;
		}
		if (!text.resizeTextForBestFit)
		{
			text.resizeTextMaxSize = text.fontSize;
			text.resizeTextMinSize = Mathf.Min(9, text.fontSize);
			text.resizeTextForBestFit = true;
		}
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Truncate;
		rt.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, inset, width);
		rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 20f);
	}

	// The proliferator mode switch of a row is a clone of the game's assembler window switch at a fixed spot. With its thumb
	// on the right (Production Speedup) it reached past the visible list and was cut off: the switch is moved left until it
	// fits, thumb on the right, left of the scrollbar.
	public static void FitIncSwitch(UIItemNode ui)
	{
		if (ui == null || ui.incToggleObj == null || ui.parentCalcWindow == null || ui.parentCalcWindow.contentScrollRect == null)
		{
			return;
		}
		Transform toggle = ui.incToggleObj.transform;
		RectTransform track = toggle.Find("inc-switch") as RectTransform;
		RectTransform thumb = toggle.Find("inc-switch/switch-thumb") as RectTransform;
		ScrollRect scroll = ui.parentCalcWindow.contentScrollRect;
		RectTransform view = scroll.viewport != null ? scroll.viewport : scroll.transform as RectTransform;
		if (track == null || thumb == null || view == null || toggle.parent == null || toggle.parent.lossyScale.x <= 0f)
		{
			return;
		}
		Vector3[] corners = new Vector3[4];
		view.GetWorldCorners(corners);
		float limit = corners[2].x;
		if (scroll.verticalScrollbar != null && scroll.verticalScrollbar.gameObject.activeInHierarchy)
		{
			((RectTransform)scroll.verticalScrollbar.transform).GetWorldCorners(corners);
			limit = Mathf.Min(limit, corners[0].x);
		}
		track.GetWorldCorners(corners);
		float right = corners[2].x;
		thumb.GetWorldCorners(corners);
		right = Mathf.Max(right, corners[2].x + (10f - thumb.anchoredPosition.x) * thumb.parent.lossyScale.x);
		float over = OverflowLocal(right, limit, toggle.parent.lossyScale.x);
		if (over > 0f)
		{
			toggle.localPosition -= new Vector3(over, 0f, 0f);
		}
	}

	// How far (in the row's units) the switch must move left so its right end stays 8 units inside the limit.
	public static float OverflowLocal(float rightWorld, float limitWorld, float scale)
	{
		return scale <= 0f ? 0f : (rightWorld - limitWorld) / scale + 8f;
	}

	private static HashSet<ItemConfig> autoRaw;

	private static List<string> pendingData;

	private static List<float> pendingX;

	private static List<float> pendingY;

	private static List<bool> pendingLarge;

	private static int pendingClosed;

	public static void SaveWindows(BinaryWriter w)
	{
		List<UICalcWindow> list = new List<UICalcWindow>();
		if (WindowsManager.closedWindows != null)
		{
			foreach (UICalcWindow closedWindow in WindowsManager.closedWindows)
			{
				if (closedWindow.windowObj != null)
				{
					list.Add(closedWindow);
				}
			}
		}
		int count = list.Count;
		if (WindowsManager.windows != null)
		{
			foreach (UICalcWindow window in WindowsManager.windows)
			{
				if (window.windowObj != null)
				{
					list.Add(window);
				}
			}
		}
		List<ItemConfig> list2 = new List<ItemConfig>();
		if (autoRaw != null && autoRaw.Count > 0)
		{
			foreach (UICalcWindow w2 in list)
			{
				var cfgs = w2.solution?.userPreference?.itemConfigs;
				if (cfgs == null) continue;
				foreach (ItemConfig cfg in cfgs.Values)
				{
					if (cfg.consideredAsOre && autoRaw.Contains(cfg))
					{
						cfg.consideredAsOre = false;
						list2.Add(cfg);
					}
				}
			}
		}
		try
		{
			w.Write(1);
			w.Write(count);
			w.Write(list.Count);
			foreach (UICalcWindow item2 in list)
			{
				Vector3 localPosition = item2.windowObj.transform.localPosition;
				w.Write(item2.Copy());
				w.Write(localPosition.x);
				w.Write(localPosition.y);
				w.Write(item2.isLargeWindow);
			}
		}
		finally
		{
			foreach (ItemConfig item3 in list2)
			{
				item3.consideredAsOre = true;
			}
		}
	}

	public static void LoadWindows(BinaryReader r)
	{
		pendingData = null;
		if (r.ReadInt32() == 1)
		{
			int num = r.ReadInt32();
			int num2 = r.ReadInt32();
			List<string> list = new List<string>();
			pendingX = new List<float>();
			pendingY = new List<float>();
			pendingLarge = new List<bool>();
			for (int i = 0; i < num2; i++)
			{
				list.Add(r.ReadString());
				pendingX.Add(r.ReadSingle());
				pendingY.Add(r.ReadSingle());
				pendingLarge.Add(r.ReadBoolean());
			}
			pendingClosed = num;
			pendingData = list;
		}
	}

	public static void ClearPendingWindows(bool closeExisting = false)
	{
		if (closeExisting)
		{
			pendingData = new List<string>();
			pendingX = new List<float>();
			pendingY = new List<float>();
			pendingLarge = new List<bool>();
			pendingClosed = 0;
		}
		else
		{
			pendingData = null;
		}
		ClearAutoRawAll();
	}

	public static void ClearAutoRawAll()
	{
		autoRaw?.Clear();
	}

	public static Vector2 ClampWindowPos(float x, float y, float resX, float resY)
	{
		if (float.IsNaN(x) || float.IsInfinity(x)) x = 0f;
		if (float.IsNaN(y) || float.IsInfinity(y)) y = 0f;
		if (resX > 200f && resY > 200f)
		{
			float halfX = resX * 0.5f, halfY = resY * 0.5f;
			x = Mathf.Clamp(x, -halfX, halfX - 160f);
			y = Mathf.Clamp(y, -halfY + 80f, halfY);
		}
		return new Vector2(x, y);
	}

	public static void ApplyPendingWindows()
	{
		if (pendingData == null || !GameMain.isRunning || DSPGame.IsMenuDemo || !CalcDB.inited || WindowsManager.windows == null)
		{
			return;
		}
		List<string> list = pendingData;
		pendingData = null;
		ClearAutoRawAll();
		for (int num = WindowsManager.windows.Count - 1; num >= 0; num--)
		{
			WindowsManager.windows[num].CloseWindow();
		}
		foreach (UICalcWindow closedWindow in WindowsManager.closedWindows)
		{
			UnityEngine.Object.Destroy(closedWindow.windowObj);
		}
		WindowsManager.closedWindows.Clear();
		for (int i = 0; i < list.Count; i++)
		{
			UICalcWindow uICalcWindow = WindowsManager.OpenOne(forceNewWindow: true);
			if (!uICalcWindow.TryPaste(list[i]))
			{
				Utils.logger.LogWarning("Saved calculator window " + i + " could not be restored.");
			}
			Vector3 localPosition = uICalcWindow.windowObj.transform.localPosition;
			Vector2 clamped = ClampWindowPos(pendingX[i], pendingY[i], WindowsManager.UIResolutionX, WindowsManager.UIResolutionY);
			uICalcWindow.windowObj.transform.localPosition = new Vector3(clamped.x, clamped.y, localPosition.z);
			uICalcWindow.isLargeWindow = pendingLarge[i];
			if (i < pendingClosed)
			{
				uICalcWindow.CloseWindow();
			}
		}
	}

	private static bool IsRaw(UserPreference pref, int itemId)
	{
		if (!CalcDB.itemDict.TryGetValue(itemId, out var value))
		{
			return true;
		}
		bool flag = value.defaultAsOre || value.recipes.Count == 0;
		if (pref.itemConfigs.TryGetValue(itemId, out var value2))
		{
			flag = value2.consideredAsOre || flag;
			if (value2.forceNotOre && value.recipes.Count > 0)
			{
				flag = false;
			}
		}
		return flag;
	}

	private const int MustNeedBudget = 8192;

	private static bool MustNeed(UserPreference pref, int itemId, int target, HashSet<int> path, HashSet<int> no, ref int budget, out bool hitCycle)
	{
		hitCycle = false;
		if (itemId == target)
		{
			return true;
		}
		if (no.Contains(itemId) || IsRaw(pref, itemId))
		{
			return false;
		}
		if (budget <= 0)
		{
			hitCycle = true;
			return false;
		}
		budget--;
		if (!path.Add(itemId))
		{
			hitCycle = true;
			return false;
		}
		bool flag;
		bool childCycle = false;
		if (pref.itemConfigs.TryGetValue(itemId, out var value) && value.recipeID > 0 && CalcDB.recipeDict.TryGetValue(value.recipeID, out var value2))
		{
			flag = RecipeNeeds(pref, value2, target, path, no, ref budget, out childCycle);
		}
		else
		{
			flag = true;
			foreach (NormalizedRecipe recipe in CalcDB.itemDict[itemId].recipes)
			{
				if (!RecipeNeeds(pref, recipe, target, path, no, ref budget, out bool rc))
				{
					flag = false;
					childCycle |= rc;
					break;
				}
			}
		}
		path.Remove(itemId);
		hitCycle = childCycle;
		if (!flag && !childCycle)
		{
			no.Add(itemId);
		}
		return flag;
	}

	private static bool RecipeNeeds(UserPreference pref, NormalizedRecipe r, int target, HashSet<int> path, HashSet<int> no, ref int budget, out bool hitCycle)
	{
		hitCycle = false;
		for (int i = 0; i < r.resources.Length; i++)
		{
			if (r.resourceCounts[i] > 0)
			{
				if (MustNeed(pref, r.resources[i], target, path, no, ref budget, out bool c))
				{
					return true;
				}
				hitCycle |= c;
			}
		}
		return false;
	}

	public static void SyncRecipeTimes()
	{
		if (CalcDB.recipeDict == null)
		{
			return;
		}
		foreach (NormalizedRecipe value in CalcDB.recipeDict.Values)
		{
			if (value != null && value.oriProto != null && value.ID >= 0 && value.type != NormalizedRecipe.factionateType)
			{
				int timeSpend = value.oriProto.TimeSpend;
				if (timeSpend > 0)
				{
					value.time = (double)timeSpend / 60.0;
				}
			}
		}
	}

	public static void ClearAutoRaw(UserPreference userPreference)
	{
		if (autoRaw == null || userPreference == null)
		{
			return;
		}
		foreach (ItemConfig value in userPreference.itemConfigs.Values)
		{
			if (autoRaw.Remove(value))
			{
				value.consideredAsOre = false;
			}
		}
	}

	public static void BreakForcedLoops(SolutionTree tree)
	{
		UserPreference userPreference = tree.userPreference;
		if (autoRaw == null)
		{
			autoRaw = new HashSet<ItemConfig>();
		}
		ClearAutoRaw(userPreference);
		foreach (ItemConfig item in new List<ItemConfig>(userPreference.itemConfigs.Values))
		{
			if (item.recipeID <= 0 || IsRaw(userPreference, item.ID) || !CalcDB.recipeDict.TryGetValue(item.recipeID, out var value))
			{
				continue;
			}
			// A loop that shrinks every round is closed by the solver (Loops): its items stay made.
			if (Loops.Gain(userPreference, LoopThrough(tree, item.ID)) < Loops.MaxGain)
			{
				continue;
			}
			List<int> list = new List<int>();
			bool flag = false;
			for (int i = 0; i < value.resources.Length; i++)
			{
				int num = value.resources[i];
				int mustNeedBudget = MustNeedBudget;
				if (value.resourceCounts[i] > 0 && !IsRaw(userPreference, num) && MustNeed(userPreference, num, item.ID, new HashSet<int>(), new HashSet<int>(), ref mustNeedBudget, out _))
				{
					list.Add(num);
					if (userPreference.itemConfigs.TryGetValue(num, out var value2) && value2.forceNotOre)
					{
						flag = true;
					}
				}
			}
			if (list.Count == 0)
			{
				continue;
			}
			if (flag)
			{
				if (!item.forceNotOre && !IsTarget(tree, item.ID))
				{
					item.consideredAsOre = true;
					autoRaw.Add(item);
				}
				continue;
			}
			foreach (int item2 in list)
			{
				if (!userPreference.itemConfigs.TryGetValue(item2, out var value3))
				{
					value3 = new ItemConfig(item2);
					userPreference.itemConfigs[item2] = value3;
				}
				value3.consideredAsOre = true;
				autoRaw.Add(value3);
			}
		}
	}

	private static bool IsTarget(SolutionTree tree, int itemId)
	{
		foreach (ItemTarget target in tree.targets)
		{
			if (target.itemId == itemId)
			{
				return true;
			}
		}
		return false;
	}

	// X on a raw row. The original keeps the change even when the solve then hits a loop, so the window empties while its
	// popup says the change will not take effect; here the click is undone in that case and the previous result comes back.
	public static double ParseSpeed(string text)
	{
		if (string.IsNullOrWhiteSpace(text)) return 0.0;
		if (!double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double speed)) return 0.0;
		return double.IsNaN(speed) || double.IsInfinity(speed) ? 0.0 : speed;
	}

	public static void RemoveFromRaw(UIItemNodeSimple ui)
	{
		double speed = ParseSpeed(ui.parentCalcWindow.speedInputObj.GetComponent<InputField>().text);
		bool made = MakeInstead(ui.parentCalcWindow.solution, ui.itemNode.itemId, speed, out List<int> loop);
		ui.parentCalcWindow.RefreshAll();
		if (!made && loop.Count > 1)
		{
			var names = new List<string>();
			foreach (int id in loop) names.Add(Utils.GetItemName(id));
			UIRealtimeTip.Popup(Utils.GetItemName(loop[0]) + " is not made: it closes a production loop\n" + string.Join(" -> ", names.ToArray())
				+ "\nThe calculator cannot make every item of a loop. Keep one of them as a raw resource.", false);
		}
	}

	// Product row: right click on the item's picture counts it as raw again, the opposite of X in the raw list.
	public static void RightClickToRaw(UIItemNode ui)
	{
		if (ui.itemNode == null || ui.obj == null || !CalcDB.itemDict.TryGetValue(ui.itemNode.itemId, out var data) || data.recipes.Count == 0) return;
		Transform icon = ui.obj.transform.Find("icon");
		UIButton button = icon == null ? null : (UIButton)icon.GetComponent(typeof(UIButton));
		if (button != null) button.onRightClick += delegate { ui.OnConsiderAsRawOreButtonClick(); };
	}

	// The items the solver would walk through from itemId back to itemId: each item's chosen recipe (or its first),
	// inputs that are raw end the walk. Empty when there is no such loop.
	public static List<int> LoopThrough(SolutionTree solution, int itemId)
	{
		var path = new List<int>();
		var dead = new HashSet<int>();
		return Walk(solution.userPreference, itemId, itemId, path, dead) ? path : new List<int>();
	}

	private static bool Walk(UserPreference pref, int item, int target, List<int> path, HashSet<int> dead)
	{
		if (path.Count > 0 && item == target)
		{
			path.Add(item);
			return true;
		}
		if (dead.Contains(item) || path.Contains(item) || IsRaw(pref, item)) return false;
		NormalizedRecipe recipe = null;
		if (pref.itemConfigs.TryGetValue(item, out var c) && c.recipeID > 0) CalcDB.recipeDict.TryGetValue(c.recipeID, out recipe);
		if (recipe == null) recipe = CalcDB.itemDict[item].recipes[0];
		path.Add(item);
		for (int i = 0; i < recipe.resources.Length; i++)
			if (recipe.resourceCounts[i] > 0 && Walk(pref, recipe.resources[i], target, path, dead)) return true;
		path.RemoveAt(path.Count - 1);
		dead.Add(item);
		return false;
	}

	// Returns false when the item could not be made (loop) and its setting was put back; loop: the loop it closed.
	public static bool MakeInstead(SolutionTree solution, int itemId, double speed, out List<int> loop)
	{
		loop = new List<int>();
		UserPreference pref = solution.userPreference;
		bool had = pref.itemConfigs.TryGetValue(itemId, out ItemConfig c);
		bool force = had && c.forceNotOre, raw = had && c.consideredAsOre;
		if (!had)
		{
			c = pref.itemConfigs[itemId] = new ItemConfig(itemId);
		}
		c.forceNotOre = true;
		c.consideredAsOre = false;
		if (TrySolve(solution, speed))
		{
			return true;
		}
		loop = LoopThrough(solution, itemId);
		if (had)
		{
			c.forceNotOre = force;
			c.consideredAsOre = raw;
		}
		else
		{
			pref.itemConfigs.Remove(itemId);
		}
		TrySolve(solution, speed);
		return false;
	}

	private static bool TrySolve(SolutionTree solution, double speed)
	{
		try
		{
			return solution.ReSolve(speed);
		}
		catch (System.NullReferenceException)  // the loop popup without a game UI (offline check)
		{
			return false;
		}
	}

	public static double ListedNeed(ItemNode n)
	{
		// Fully covered by by-products of other rows: hidden if it is raw, or if no machine of its own makes it
		// (no recipe, or its recipe is one of those by-product sources and is counted on that row).
		if (n.byProductRecipes.Count > 0 && n.speedFromOre <= 0.001 && n.satisfiedSpeed >= n.needSpeed - 0.001
			&& (n.IsOre(n.solutionTree.userPreference) || n.mainRecipe == null || n.mainRecipe.count <= 0.001 || n.byProductRecipes.Contains(n.mainRecipe)))
		{
			return 0.0;
		}
		return n.needSpeed;
	}

	public static void MarkSharedRecipe(UIItemNode ui)
	{
		if (ui.assemblerCountText == null || ui.itemNode == null || ui.itemNode.mainRecipe == null || ui.parentCalcWindow == null)
		{
			return;
		}
		UIItemNode uIItemNode = null;
		foreach (UIItemNode uiItemNode in ui.parentCalcWindow.uiItemNodes)
		{
			if (uiItemNode.itemNode != null && uiItemNode.itemNode.mainRecipe != null && uiItemNode.itemNode.mainRecipe.ID == ui.itemNode.mainRecipe.ID)
			{
				uIItemNode = uiItemNode;
				break;
			}
		}
		UIButton uIButton = (UIButton)ui.assemblerCountTextObj.GetComponent(typeof(UIButton));
		string text = ui.assemblerCountText.text;
		bool flag = text.StartsWith("(");
		if (uIItemNode == null || uIItemNode == ui)
		{
			if (flag)
			{
				ui.assemblerCountText.text = text.Substring(1, text.Length - 2);
			}
			ui.assemblerCountText.color = UICalcWindow.TextWhiteColor;
			if (uIButton != null && uIButton.tips.tipTitle == "Shared machines")
			{
				uIButton.tips.tipTitle = "";
				uIButton.tips.tipText = "";
			}
			return;
		}
		if (!flag)
		{
			ui.assemblerCountText.text = "(" + text + ")";
		}
		Color textWhiteColor = UICalcWindow.TextWhiteColor;
		ui.assemblerCountText.color = new Color(textWhiteColor.r, textWhiteColor.g, textWhiteColor.b, 0.45f);
		if (uIButton != null)
		{
			uIButton.tips.tipTitle = "Shared machines";
			uIButton.tips.tipText = "Same " + ui.itemNode.mainRecipe.recipeNorm.oriProto.name + " machines as the " + Utils.GetItemName(uIItemNode.itemNode.itemId) + " row. Build them once.";
		}
	}

	// icon null: the item's own picture. mark: a small picture in the corner (the vein for raw supply), so a card is never
	// just the stock vein icon, nor empty when a recipe's IconPath does not load.
	private static void AddSourceCard(UICalcWindow w, int focusItem, Sprite icon, double speed, string title, string text, Sprite mark = null)
	{
		UIItemNodeSimple uIItemNodeSimple = new UIItemNodeSimple(new ItemNode(focusItem, 0.0, w.solution), isResources: false, w);
		uIItemNodeSimple.outputText.text = Utils.KMG(speed);
		Transform transform = uIItemNodeSimple.obj.transform.Find("icon");
		Image image = (Image)transform.GetComponent(typeof(Image));
		if (icon == null)
		{
			ItemProto item = LDB.items.Select(focusItem);
			icon = (item != null) ? item.iconSprite : null;
		}
		image.sprite = icon;
		if (mark != null)
		{
			GameObject corner = new GameObject("source-mark", typeof(RectTransform), typeof(Image));
			corner.transform.SetParent(transform, false);
			RectTransform rt = (RectTransform)corner.transform;
			rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
			rt.anchoredPosition = new Vector2(4f, -4f);
			rt.sizeDelta = new Vector2(16f, 16f);
			Image markImage = corner.GetComponent<Image>();
			markImage.sprite = mark;
			markImage.raycastTarget = false;
		}
		UIButton obj = (UIButton)transform.GetComponent(typeof(UIButton));
		obj.tips.itemId = 0;
		obj.tips.tipTitle = title;
		obj.tips.tipText = text;
		obj.tips.width = 220;
		w.uiSideItemNodes.Add(uIItemNodeSimple);
	}

	public static void AddSourcesSection(UICalcWindow w)
	{
		if (w.solution == null || w.solution.itemNodes == null || w.uiSideItemNodes == null)
		{
			return;
		}
		bool flag = false;
		foreach (ItemNode value in w.solution.itemNodes.Values)
		{
			if (value.byProductRecipes.Count == 0)
			{
				continue;
			}
			List<RecipeInfo> list = new List<RecipeInfo>();
			if (value.mainRecipe != null && value.mainRecipe.count > 0.001)
			{
				list.Add(value.mainRecipe);
			}
			foreach (RecipeInfo byProductRecipe in value.byProductRecipes)
			{
				if (byProductRecipe != null && byProductRecipe != value.mainRecipe && byProductRecipe.count > 0.001 && byProductRecipe.GetOutputSpeedByItemId(value.itemId) > 0.001)
				{
					list.Add(byProductRecipe);
				}
			}
			bool flag2 = value.speedFromOre > 0.001;
			if (list.Count + (flag2 ? 1 : 0) < 2)
			{
				continue;
			}
			if (!flag)
			{
				while (w.uiSideItemNodes.Count % 3 != 0)
				{
					w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
				}
				w.uiSideItemNodes.Add(new UIItemNodeSimple("Item sources", w));
				w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
				w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
				flag = true;
			}
			UIItemNodeSimple uIItemNodeSimple = new UIItemNodeSimple(value, isResources: false, w);
			uIItemNodeSimple.outputText.text = Utils.KMG(value.satisfiedSpeed);
			w.uiSideItemNodes.Add(uIItemNodeSimple);
			string itemName = Utils.GetItemName(value.itemId);
			foreach (RecipeInfo item in list)
			{
				if (w.uiSideItemNodes.Count % 3 == 0)
				{
					w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
				}
				NormalizedRecipe recipeNorm = item.recipeNorm;
				AddSourceCard(w, (recipeNorm.products.Length != 0) ? recipeNorm.products[0] : value.itemId, recipeNorm.oriProto.iconSprite, item.GetOutputSpeedByItemId(value.itemId), recipeNorm.oriProto.name, itemName + " from this recipe" + ((item == value.mainRecipe) ? " (main product)" : " (by-product)"));
			}
			if (flag2)
			{
				if (w.uiSideItemNodes.Count % 3 == 0)
				{
					w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
				}
				AddSourceCard(w, value.itemId, null, value.speedFromOre, "Raw", itemName + " supplied from outside (Raw Resources Demands)", UIItemNodeSimple.oreSprite);
			}
			while (w.uiSideItemNodes.Count % 3 != 0)
			{
				w.uiSideItemNodes.Add(new UIItemNodeSimple("", w));
			}
		}
	}

	public static void GBPreferMainOutputRecipes()
	{
		if (!CompatManager.GB)
		{
			return;
		}
		foreach (KeyValuePair<int, ItemData> item2 in CalcDB.itemDict)
		{
			List<NormalizedRecipe> recipes = item2.Value.recipes;
			if (recipes.Count < 2 || (recipes[0].products.Length != 0 && recipes[0].products[0] == item2.Key && !CalculatorPatch.Patches.IsAlternative(recipes[0])))
			{
				continue;
			}
			for (int i = 1; i < recipes.Count; i++)
			{
				if (recipes[i].products.Length != 0 && recipes[i].products[0] == item2.Key && !CalculatorPatch.Patches.IsAlternative(recipes[i]))
				{
					NormalizedRecipe item = recipes[i];
					recipes.RemoveAt(i);
					recipes.Insert(0, item);
					break;
				}
			}
		}
	}

	private static bool GBFilterAccepts(int machineType, int recipeType)
	{
		switch (machineType)
		{
		case 12:
			if (recipeType != 2 && recipeType != 3 && recipeType != 4 && recipeType != 5 && recipeType != 9 && recipeType != 10 && recipeType != 15)
			{
				return recipeType == 16;
			}
			return true;
		case 17:
			if (recipeType != 2 && recipeType != 3)
			{
				return recipeType == 16;
			}
			return true;
		case 18:
			if (recipeType != 4)
			{
				return recipeType == 9;
			}
			return true;
		case 19:
			if (recipeType != 1 && recipeType != 11)
			{
				return recipeType == 13;
			}
			return true;
		default:
			return false;
		}
	}

	public static void AddGBFilterMachines()
	{
		if (!CompatManager.GB)
		{
			return;
		}
		ItemProto[] dataArray = LDB.items.dataArray;
		foreach (ItemProto itemProto in dataArray)
		{
			if (itemProto == null)
			{
				continue;
			}
			PrefabDesc prefabDesc = LDB.models.Select(itemProto.ModelIndex)?.prefabDesc;
			if (prefabDesc == null || !prefabDesc.isAssembler || !CalcDB.assemblerDict.TryGetValue(itemProto.ID, out var value))
			{
				continue;
			}
			int assemblerRecipeType = (int)prefabDesc.assemblerRecipeType;
			foreach (KeyValuePair<int, List<AssemblerData>> item in CalcDB.assemblerListByType)
			{
				if (GBFilterAccepts(assemblerRecipeType, item.Key) && !item.Value.Contains(value))
				{
					item.Value.Add(value);
				}
			}
		}
	}

	private static double Multiplier(RecipeInfo r, double baseMultiplier)
	{
		return baseMultiplier + r.bonusFactor - 1.0;
	}

	private static double BaseMultiplier(RecipeInfo r, int itemId)
	{
		double num = 1.0 + r.CalcOutputDiracInc(itemId) + r.bonusInc;
		int incLevel = r.incLevel;
		if (r.isInc && incLevel >= 0 && incLevel < Cargo.incTableMilli.Length)
		{
			num += Utils.GetIncMilli(incLevel, r.userPreference);
		}
		return num;
	}

	private static bool Inferior(RecipeInfo r, int itemId, int firstProduct)
	{
		if (r.userPreference.inferior && itemId == 1501 && firstProduct == 1501)
		{
			return !r.useIA;
		}
		return false;
	}

	public static double CalcCountByOutputSpeed(RecipeInfo r, int itemId, double speed)
	{
		if (!r.productIndices.TryGetValue(itemId, out var value))
		{
			return 0.0;
		}
		NormalizedRecipe recipeNorm = r.recipeNorm;
		if (Inferior(r, itemId, recipeNorm.products[0]))
		{
			speed = speed * (double)recipeNorm.productCounts[0] / (double)(recipeNorm.productCounts[0] + 1);
		}
		return speed / (double)recipeNorm.productCounts[value] * recipeNorm.time / Multiplier(r, BaseMultiplier(r, itemId));
	}

	public static double GetOutputSpeedByChangedCount(RecipeInfo r, int itemId, double changedCount)
	{
		if (!r.productIndices.TryGetValue(itemId, out var value))
		{
			Utils.logger.LogWarning("Output requested for item " + itemId + " that recipe " + r.ID + " does not produce.");
			return 0.0;
		}
		NormalizedRecipe recipeNorm = r.recipeNorm;
		return (Inferior(r, itemId, recipeNorm.products[0]) ? ((double)(recipeNorm.productCounts[0] + 1) / (double)recipeNorm.productCounts[0]) : 1.0) * changedCount * (double)recipeNorm.productCounts[value] / recipeNorm.time * Multiplier(r, BaseMultiplier(r, itemId));
	}

	public static double GetOutputSpeedOriProto(RecipeInfo r, int index, double changedCount)
	{
		RecipeProto oriProto = r.recipeNorm.oriProto;
		int itemId = oriProto.Results[index];
		return (Inferior(r, itemId, oriProto.Results[0]) ? ((double)(oriProto.ResultCounts[0] + 1) / (double)oriProto.ResultCounts[0]) : 1.0) * changedCount * (double)oriProto.ResultCounts[index] / r.recipeNorm.time * Multiplier(r, BaseMultiplier(r, itemId));
	}

	// DSPCalculator 1.0.0's LPProductionCalculator.GetEffectiveRates multiplies bonusFactor into (1 + dirac + inc)
	// instead of adding it (GenesisBook Negentropy Smelter) and inverts the TCFV Inferior factor. Keep LP output
	// rates identical to RecipeInfo and the real game.
	public static void FixLpOutputRates(RecipeInfo probe, NormalizedRecipe recipe, Dictionary<int, double> outputRates)
	{
		if (probe == null || recipe == null || outputRates == null)
		{
			return;
		}
		double time = (recipe.time < 0.001) ? 0.001 : recipe.time;
		outputRates.Clear();
		for (int i = 0; i < recipe.products.Length; i++)
		{
			if (recipe.productCounts[i] <= 0)
			{
				continue;
			}
			int itemId = recipe.products[i];
			double inf = Inferior(probe, itemId, recipe.products[0]) ? ((double)(recipe.productCounts[0] + 1) / (double)recipe.productCounts[0]) : 1.0;
			double rate = inf * (double)recipe.productCounts[i] / time * Multiplier(probe, BaseMultiplier(probe, itemId));
			outputRates[itemId] = outputRates.TryGetValue(itemId, out double existing) ? (existing + rate) : rate;
		}
	}

	// Candidate recipes for DSPCalculator 1.0.0's LPProductionCalculator.BuildModel:
	// - Never include context-dependent recipes (e.g. GenesisBook 429 Material Recovery, 0 inputs).
	// - When the user did not pick a specific recipe for an item that has normal recipes, leave out BUG_OreEnrichment
	//   and BUG_Reclamation alternatives so LP does not quietly route through enriched/catalysed/trash-converter paths
	//   until the player picks one. Items that only have alternative recipes (gold/silver dusts, anode slime, or Dark Fog
	//   items after clicking X) keep them.
	public static List<NormalizedRecipe> LpRecipes(ItemData item, UserPreference pref)
	{
		return LpRecipes(item, pref, CalculatorPatch.Patches.Enrichment, CalculatorPatch.Patches.ReclamationLoaded);
	}

	public static List<NormalizedRecipe> LpRecipes(ItemData item, UserPreference pref, bool enrichment, bool reclamation)
	{
		if (item == null || item.recipes == null || item.recipes.Count == 0)
		{
			return item?.recipes;
		}
		int picked = (pref != null && pref.itemConfigs != null && pref.itemConfigs.TryGetValue(item.ID, out var cfg) && cfg.recipeID > 0) ? cfg.recipeID : -1;
		bool hasNormal = false;
		bool hasContext = false;
		bool hasAlt = false;
		foreach (NormalizedRecipe r in item.recipes)
		{
			if (r.oriProto != null && RecipeUpdates.ContextDependent(r.oriProto))
			{
				hasContext = true;
			}
			else if ((enrichment && CalculatorPatch.Patches.IsEnrichmentRecipe(r.ID)) || (reclamation && r.type == CalculatorPatch.Patches.ReclamationType))
			{
				hasAlt = true;
			}
			else
			{
				hasNormal = true;
			}
		}
		bool dropAlt = picked <= 0 && hasNormal && hasAlt;
		if (!hasContext && !dropAlt)
		{
			return item.recipes;
		}
		List<NormalizedRecipe> filtered = new List<NormalizedRecipe>(item.recipes.Count);
		foreach (NormalizedRecipe r in item.recipes)
		{
			if (r.oriProto != null && RecipeUpdates.ContextDependent(r.oriProto))
			{
				continue;
			}
			if (dropAlt && ((enrichment && CalculatorPatch.Patches.IsEnrichmentRecipe(r.ID)) || (reclamation && r.type == CalculatorPatch.Patches.ReclamationType)))
			{
				continue;
			}
			filtered.Add(r);
		}
		return filtered;
	}
}
